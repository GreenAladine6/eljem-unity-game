using UnityEngine;
using ElJem.Characters.Data;
using ElJem.Characters.Dialogue;
using ElJem.Characters.NPC;
using ElJem.Characters.Timeline;
using ElJem.Discovery;

namespace ElJem.Characters.Interaction
{
    /// <summary>
    /// Reusable interaction component placed on every NPC prefab.
    /// Reads CharacterIdentityData + DialogueData without requiring per-NPC scripts.
    /// </summary>
    [RequireComponent(typeof(NPCBehaviorController))]
    public class NPCInteractable : MonoBehaviour, IInteractable
    {
        [Header("NPC Data")]
        [SerializeField] private CharacterIdentityData identity;
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private Transform headLookTarget;

        private NPCBehaviorController _behavior;

        public CharacterIdentityData Identity => identity != null ? identity : (_behavior != null ? _behavior.Identity : null);
        public DialogueData Dialogue => dialogue;

        public string InteractionPrompt
        {
            get
            {
                var id = Identity;
                string nameText = id != null && !string.IsNullOrEmpty(id.displayName) ? id.displayName : gameObject.name;
                return $"Talk to {nameText}";
            }
        }

        public InteractionType InteractionType => InteractionType.TalkNPC;
        public Transform LookTarget => headLookTarget != null ? headLookTarget : transform;

        private void Awake()
        {
            _behavior = GetComponent<NPCBehaviorController>();
            if (identity == null && _behavior != null)
                identity = _behavior.Identity;

            if (headLookTarget == null)
            {
                var anchor = new GameObject("LookTarget");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = new Vector3(0f, 1.58f, 0f);
                headLookTarget = anchor.transform;
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            var id = Identity;
            if (id != null && HistoricalTimelineManager.Instance != null)
            {
                if (id.historicalPeriod != HistoricalTimelineManager.Instance.CurrentPeriod)
                    return false;
            }
            return dialogue != null && dialogue.lines != null && dialogue.lines.Count > 0;
        }

        public void Interact(PlayerInteractionController interactor)
        {
            if (_behavior == null)
                _behavior = GetComponent<NPCBehaviorController>();

            Transform playerLookPoint = interactor != null ? interactor.HeadLookPoint : null;
            if (_behavior != null)
                _behavior.BeginInteraction(playerLookPoint);

            var waypointWalker = GetComponent<RomanWaypointWalker>();
            if (waypointWalker != null)
                waypointWalker.SetPausedForDialogue(true);
            var circularWalker = GetComponent<CircularNPCWalker>();
            if (circularWalker != null)
                circularWalker.SetPausedForDialogue(true);

            var storyLoc = GetComponent<NPCStoryLocation>();
            if (storyLoc != null)
                storyLoc.NotifyDialogueStarted();

            var ancientObj = GetComponent<AncientStoryObjective>();

            var ui = DialogueUIController.EnsureExists();
            ui.StartDialogue(Identity, dialogue, _behavior, () =>
            {
                if (_behavior != null)
                    _behavior.EndInteraction();
                if (waypointWalker != null)
                    waypointWalker.SetPausedForDialogue(false);
                if (circularWalker != null)
                    circularWalker.SetPausedForDialogue(false);
                if (interactor != null)
                    interactor.EndActiveInteraction();
                if (storyLoc != null)
                    storyLoc.NotifyDialogueFinished(dialogue);
                if (ancientObj != null)
                    ancientObj.NotifyCompleted();
            });
        }

        public void Configure(CharacterIdentityData profile, DialogueData dialogueAsset)
        {
            identity = profile;
            dialogue = dialogueAsset;
            if (_behavior == null)
                _behavior = GetComponent<NPCBehaviorController>();
            if (_behavior != null)
                _behavior.Configure(profile);
        }
    }
}
