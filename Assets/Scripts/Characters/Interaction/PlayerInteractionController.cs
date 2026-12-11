using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ElJem.Characters.Dialogue;
using ElJem.Characters.NPC;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;
using ElJem;

namespace ElJem.Characters.Interaction
{
    /// <summary>
    /// Handles two distinct interaction modes on the Player:
    ///
    ///   E  — inspect nearest IInteractable (NPC or artifact, sphere-cast, existing system)
    ///   T  — talk to NPC directly in front of the player (3 m raycast forward)
    ///       Press T once: face NPC, NPC faces player, play Talk anims, show dialogue.
    ///       Press T again: end talk, return to locomotion.
    /// </summary>
    public class PlayerInteractionController : MonoBehaviour
    {
        [Header("Detection (E — inspect)")]
        [SerializeField] private float detectionRadius = 2.8f;
        [SerializeField] private LayerMask interactableMask = ~0;

        [Header("Talk Detection (T — talk)")]
        [SerializeField] private float talkRange   = 3.0f;
        [SerializeField] private float talkOriginY = 1.1f;   // height offset for raycast origin

        [Header("References")]
        [SerializeField] private ThirdPersonCharacterController playerController;
        [SerializeField] private ThirdPersonCameraRig            cameraRig;
        [SerializeField] private Transform headLookPoint;

        [Header("Input Actions (optional)")]
        [SerializeField] private InputActionReference interactAction;    // E
        [SerializeField] private InputActionReference talkAction;        // T

        // ── sample dialogue ──
        private static readonly string[] PlayerLines = {
            "Hello! Can you tell me about this place?"
        };
        private static readonly string[] NpcLines = {
            "Welcome! I can tell you more about its history."
        };

        // ── internal ──
        private readonly Collider[] _overlapResults = new Collider[24];
        private IInteractable _currentTarget;
        private bool _isInteracting;    // E-based interaction
        private bool _isTalking;        // T-based talk
        private NPCBehaviorController _talkingNpc;
        private CircularNPCWalker _talkingWalker;
        private ElJemGameplayHud _gameplayHud;

        // ── animator hashes ──
        private static readonly int TalkHash    = Animator.StringToHash("Talk");
        private static readonly int EndTalkHash = Animator.StringToHash("EndTalk");

        // ── public ──
        public bool IsTalking => _isTalking;
        public ThirdPersonCharacterController PlayerController => playerController;
        public Transform HeadLookPoint => headLookPoint != null ? headLookPoint : transform;

        // ─────────────────────────────────────────────────────────────────────
        public void ConfigureReferences(ThirdPersonCharacterController ctrl, ThirdPersonCameraRig rig, ElJemGameplayHud hud = null)
        {
            playerController = ctrl;
            cameraRig = rig;
            if (hud != null)
                _gameplayHud = hud;
        }

        private void Awake()
        {
            _gameplayHud = FindFirstObjectByType<ElJemGameplayHud>();
            if (playerController == null)
                playerController = GetComponent<ThirdPersonCharacterController>();

            if (headLookPoint == null)
            {
                var anchor = new GameObject("PlayerHeadAnchor");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                headLookPoint = anchor.transform;
            }
        }

        private void OnEnable()
        {
            if (interactAction?.action != null) interactAction.action.Enable();
            if (talkAction?.action    != null) talkAction.action.Enable();
        }

        private void Update()
        {
            // ── Skip during timeline transitions ──
            if (HistoricalTimelineManager.Instance != null &&
                HistoricalTimelineManager.Instance.IsTransitioning)
            {
                DialogueUIController.EnsureExists().SetPrompt(null);
                _gameplayHud?.SetInteractionPrompt(null);
                return;
            }

            if (playerController != null && playerController.IsMovementLocked && !_isTalking && !_isInteracting)
            {
                _gameplayHud?.SetInteractionPrompt(null);
                return;
            }

            // ── T — Talk ──────────────────────────────────────────────────────
            if (WasTalkPressed())
            {
                if (_isTalking)
                    EndTalk();
                else
                    TryStartTalk();
                return;
            }

            // ── E — Inspect (blocked while talking) ──────────────────────────
            if (_isTalking || _isInteracting)
            {
                if (!_isTalking)
                    DialogueUIController.EnsureExists().SetPrompt(null);
                _gameplayHud?.SetInteractionPrompt(null);
                return;
            }

            UpdateNearestTarget();

            if (_currentTarget != null && WasInteractPressed())
                BeginInteraction(_currentTarget);
        }

        // ─────────────────────────────────────────────────────────────────────
        // T — Talk
        // ─────────────────────────────────────────────────────────────────────
        private void TryStartTalk()
        {
            Vector3 origin = transform.position + Vector3.up * talkOriginY;
            NPCBehaviorController npc = null;

            // 1. Forward SphereCast so standing in front of an NPC reliably detects it
            if (Physics.SphereCast(origin, 0.55f, transform.forward, out RaycastHit hit, talkRange, ~0,
                QueryTriggerInteraction.Collide))
            {
                npc = hit.collider.GetComponentInParent<NPCBehaviorController>();
            }

            // 2. Fallback: closest NPC in forward cone within talkRange
            if (npc == null)
            {
                int hits = Physics.OverlapSphereNonAlloc(origin, talkRange, _overlapResults, ~0, QueryTriggerInteraction.Collide);
                float bestDist = float.MaxValue;
                for (int i = 0; i < hits; i++)
                {
                    var col = _overlapResults[i];
                    if (col == null || col.transform.IsChildOf(transform)) continue;
                    var cand = col.GetComponentInParent<NPCBehaviorController>();
                    if (cand == null) continue;
                    Vector3 toNpc = cand.transform.position - transform.position;
                    toNpc.y = 0f;
                    if (toNpc.sqrMagnitude < 0.001f) continue;
                    if (Vector3.Dot(transform.forward, toNpc.normalized) < 0.25f) continue;
                    if (toNpc.magnitude < bestDist)
                    {
                        bestDist = toNpc.magnitude;
                        npc = cand;
                    }
                }
            }

            if (npc == null) return;

            var wiredInteractable = npc.GetComponentInParent<NPCInteractable>();
            if (wiredInteractable != null && wiredInteractable.CanInteract(gameObject))
            {
                BeginInteraction(wiredInteractable);
                return;
            }

            _isTalking = true;
            _talkingNpc = npc;
            _talkingWalker = npc.GetComponent<CircularNPCWalker>();
            if (_talkingWalker != null) _talkingWalker.SetPausedForDialogue(true);

            // Lock player movement
            if (playerController != null) playerController.SetMovementLocked(true);
            if (cameraRig        != null) cameraRig.SetDialogueFraming(true);

            // Face each other
            StartCoroutine(FaceEachOther(transform, npc.transform, 0.3f));

            // Trigger talk animations
            TriggerPlayerAnim(TalkHash);
            TriggerNpcAnim(npc, TalkHash);

            // Show prototype dialogue
            string npcName = (npc.Identity != null && !string.IsNullOrEmpty(npc.Identity.displayName))
                ? npc.Identity.displayName
                : npc.gameObject.name;
            string npcLine = (npc.Identity != null && !string.IsNullOrEmpty(npc.Identity.historicalContextBio))
                ? npc.Identity.historicalContextBio
                : NpcLines[0];

            var ui = DialogueUIController.EnsureExists();
            ui.ShowPrototypeTalkDialogue(
                PlayerLines,
                new[] { npcLine },
                npcName,
                "[T] End conversation");
        }

        private void EndTalk()
        {
            _isTalking = false;

            if (playerController != null) playerController.SetMovementLocked(false);
            if (cameraRig        != null) cameraRig.SetDialogueFraming(false);

            TriggerPlayerAnim(EndTalkHash);
            if (_talkingNpc != null)
                TriggerNpcAnim(_talkingNpc, EndTalkHash);
            if (_talkingWalker != null)
                _talkingWalker.SetPausedForDialogue(false);

            _talkingNpc = null;
            _talkingWalker = null;
            DialogueUIController.EnsureExists().HidePrototypeTalkDialogue();
        }

        // ─────────────────────────────────────────────────────────────────────
        // E — Inspect (sphere-cast)
        // ─────────────────────────────────────────────────────────────────────
        private void UpdateNearestTarget()
        {
            int hits = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up * 0.9f,
                detectionRadius,
                _overlapResults,
                interactableMask,
                QueryTriggerInteraction.Collide);

            IInteractable best      = null;
            float          bestScore = float.MaxValue;

            for (int i = 0; i < hits; i++)
            {
                Collider col = _overlapResults[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;

                var candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract(gameObject)) continue;

                Vector3 toTarget = col.transform.position - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                float anglePenalty = toTarget.sqrMagnitude > 0.01f
                    ? (1f - Vector3.Dot(transform.forward, toTarget.normalized)) * 1.15f
                    : 0f;

                float score = dist + anglePenalty;
                if (score < bestScore) { bestScore = score; best = candidate; }
            }

            _currentTarget = best;

            var ui = DialogueUIController.EnsureExists();
            if (_currentTarget != null)
            {
                ui.SetPrompt($"[E] {_currentTarget.InteractionPrompt}");
                playerController?.SetLookTarget(_currentTarget.LookTarget);
                _gameplayHud?.SetInteractionPrompt($"[E] {_currentTarget.InteractionPrompt}");
            }
            else
            {
                ui.SetPrompt(null);
                playerController?.ClearLookTarget();
                _gameplayHud?.SetInteractionPrompt(null);
            }
        }

        private void BeginInteraction(IInteractable target)
        {
            _isInteracting = true;
            DialogueUIController.EnsureExists().SetPrompt(null);

            if (playerController != null)
            {
                playerController.SetMovementLocked(true);
                playerController.SmoothFaceTarget(target.LookTarget, 0.25f);
                playerController.SetLookTarget(target.LookTarget);
            }
            cameraRig?.SetDialogueFraming(true);
            target.Interact(this);
        }

        public void EndActiveInteraction()
        {
            _isInteracting = false;
            playerController?.SetMovementLocked(false);
            playerController?.ClearLookTarget();
            cameraRig?.SetDialogueFraming(false);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────────────────
        private static IEnumerator FaceEachOther(Transform a, Transform b, float duration)
        {
            Quaternion aStart = a.rotation;
            Quaternion bStart = b.rotation;

            Vector3 ab = b.position - a.position; ab.y = 0f;
            Vector3 ba = -ab;

            Quaternion aEnd = ab.sqrMagnitude > 0.001f ? Quaternion.LookRotation(ab.normalized) : aStart;
            Quaternion bEnd = ba.sqrMagnitude > 0.001f ? Quaternion.LookRotation(ba.normalized) : bStart;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                a.rotation = Quaternion.Slerp(aStart, aEnd, p);
                b.rotation = Quaternion.Slerp(bStart, bEnd, p);
                yield return null;
            }
            a.rotation = aEnd;
            b.rotation = bEnd;
        }

        private void TriggerPlayerAnim(int hash)
        {
            var app  = GetComponent<PlayerAppearanceController>();
            var anim = app != null ? app.ActiveAnimator : null;
            if (anim != null) anim.SetTrigger(hash);
        }

        private static void TriggerNpcAnim(NPCBehaviorController npc, int hash)
        {
            if (npc == null) return;
            var anim = npc.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetTrigger(hash);
        }

        private bool WasInteractPressed()
        {
            if (interactAction?.action != null && interactAction.action.WasPressedThisFrame())
                return true;
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        }

        private bool WasTalkPressed()
        {
            if (talkAction?.action != null && talkAction.action.WasPressedThisFrame())
                return true;
            return Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
        }
    }
}
