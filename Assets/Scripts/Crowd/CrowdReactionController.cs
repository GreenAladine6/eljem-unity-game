using System.Collections.Generic;
using UnityEngine;
using ElJem.Characters.Interaction;
using ElJem.Characters.NPC;
using ElJem.Characters.Player;

namespace ElJem.Crowd
{
    public enum CrowdReactionState
    {
        Idle = 0,
        Watching = 1,
        Cheering = 2,
        Clapping = 3,
        ReactingToAttack = 4,
        CelebratingVictory = 5
    }

    /// <summary>
    /// Shared, intelligent 3-tier crowd LOD & reaction manager for Roman_ElJem.
    /// Keeps the amphitheatre populated (~200+ 3D spectators) while strictly bounding
    /// active skinned meshes, Animators, shadow casters, and CPU update cost.
    /// </summary>
    public sealed class CrowdReactionController : MonoBehaviour
    {
        public static CrowdReactionController Instance { get; private set; }

        private sealed class SpectatorSlot
        {
            public Transform root;
            public Vector3 position;
            public Animator animator;
            public CrowdSpectatorLod lod;
            public bool seated;
            public float nextIdleTime;
            public float distSqr;
            public bool inFront;
            public int phaseOffset;
        }

        private readonly List<SpectatorSlot> spectators = new List<SpectatorSlot>();
        private readonly Dictionary<string, CrowdLodBundle> lodBundleCache = new Dictionary<string, CrowdLodBundle>();
        private RuntimeAnimatorController simpleCrowdController;
        private int crowdLayer = -1;

        private int updateCursor;
        private int lodFrameCounter;
        private bool celebrationMode;
        private CrowdReactionState currentReactionState = CrowdReactionState.Idle;
        private float smoothedDeltaTime = 0.016f;

        // Scalable LOD budget (dynamically scales down slightly if hardware frame time rises)
        private int maxNearSpectators = 22;
        private int maxMediumSpectators = 56;
        private float nearDistanceSqr = 30f * 30f;
        private float mediumDistanceSqr = 52f * 52f;

        private static readonly int IsSeatedHash = Animator.StringToHash("IsSeated");
        private static readonly int WaveHash = Animator.StringToHash("Wave");
        private static readonly int TalkHash = Animator.StringToHash("Talk");
        private static readonly int PointHash = Animator.StringToHash("Point");
        private static readonly int LookAroundHash = Animator.StringToHash("LookAround");

        public CrowdReactionState CurrentReactionState => currentReactionState;
        public int SpectatorCount => spectators.Count;

        public static CrowdReactionController EnsureExists()
        {
            if (Instance != null)
                return Instance;
            Instance = FindAnyObjectByType<CrowdReactionController>();
            if (Instance != null)
                return Instance;
            var go = new GameObject("ElJem Crowd Controller");
            Instance = go.AddComponent<CrowdReactionController>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            crowdLayer = LayerMask.NameToLayer("Crowd");
            simpleCrowdController = Resources.Load<RuntimeAnimatorController>("ElJemCrowdLODs/Crowd_Simple_Animator");
        }

        public void Clear()
        {
            spectators.Clear();
            updateCursor = 0;
            lodFrameCounter = 0;
            celebrationMode = false;
            currentReactionState = CrowdReactionState.Idle;
        }

        public void RegisterSpectator(GameObject npc, bool seated, string templateName = null)
        {
            if (npc == null) return;

            // Strip or disable per-spectator scripts, IK raycasts, and colliders so 200+ spectators cost zero Update/IK/Physics time
            var inter = npc.GetComponent<NPCInteractable>();
            if (inter != null) inter.enabled = false;
            var beh = npc.GetComponent<NPCBehaviorController>();
            if (beh != null) beh.enabled = false;
            var walker = npc.GetComponent<CircularNPCWalker>();
            if (walker != null) walker.enabled = false;
            var ik = npc.GetComponentInChildren<CharacterIKController>(true);
            if (ik != null) ik.enabled = false;
            foreach (var col in npc.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            Animator anim = npc.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullCompletely;
                if (simpleCrowdController != null)
                    anim.runtimeAnimatorController = simpleCrowdController;

                anim.SetBool(IsSeatedHash, seated);
                anim.Update(Random.Range(0.02f, 0.85f));
            }

            string bundleKey = templateName;
            if (string.IsNullOrEmpty(bundleKey))
                bundleKey = npc.name;

            CrowdLodBundle bundle = GetLodBundle(bundleKey);
            SkinnedMeshRenderer smr = npc.GetComponentInChildren<SkinnedMeshRenderer>(true);

            var lod = npc.GetComponent<CrowdSpectatorLod>() ?? npc.AddComponent<CrowdSpectatorLod>();
            lod.Initialize(smr, anim, bundle, seated, crowdLayer);

            spectators.Add(new SpectatorSlot
            {
                root = npc.transform,
                position = npc.transform.position,
                animator = anim,
                lod = lod,
                seated = seated,
                nextIdleTime = Time.time + Random.Range(0.8f, 6.5f),
                phaseOffset = spectators.Count
            });
        }

        private CrowdLodBundle GetLodBundle(string templateName)
        {
            if (string.IsNullOrEmpty(templateName))
                return null;
            if (lodBundleCache.TryGetValue(templateName, out var cached))
                return cached;
            var loaded = Resources.Load<CrowdLodBundle>("ElJemCrowdLODs/" + templateName + "_LOD");
            lodBundleCache[templateName] = loaded;
            return loaded;
        }

        public void SetReactionState(CrowdReactionState state)
        {
            currentReactionState = state;
            switch (state)
            {
                case CrowdReactionState.CelebratingVictory:
                    SetCelebrationMode(true);
                    break;
                case CrowdReactionState.Cheering:
                    TriggerWaveReaction(0.70f, cheerStrong: true);
                    break;
                case CrowdReactionState.Clapping:
                case CrowdReactionState.ReactingToAttack:
                    TriggerWaveReaction(0.50f, cheerStrong: false);
                    break;
                case CrowdReactionState.Watching:
                    celebrationMode = false;
                    TriggerWaveReaction(0.25f, cheerStrong: false);
                    break;
                default:
                    celebrationMode = false;
                    break;
            }
        }

        public void TriggerWaveReaction(float fraction, bool cheerStrong)
        {
            if (spectators.Count == 0) return;

            currentReactionState = cheerStrong ? CrowdReactionState.Cheering : CrowdReactionState.Clapping;
            float now = Time.time;

            for (int i = 0; i < spectators.Count; i++)
            {
                var slot = spectators[i];
                if (Random.value > fraction) continue;

                if (slot.lod != null)
                {
                    if (slot.lod.CurrentTier == CrowdSpectatorLod.LodTier.Far)
                    {
                        slot.lod.SetFarCheering(cheerStrong || celebrationMode);
                        slot.nextIdleTime = now + Random.Range(2.0f, 5.0f);
                        continue;
                    }
                }

                if (slot.animator == null || !slot.animator.enabled)
                    continue;

                int trigger = cheerStrong
                    ? (Random.value > 0.35f ? WaveHash : PointHash)
                    : (Random.value > 0.5f ? TalkHash : LookAroundHash);
                slot.animator.SetTrigger(trigger);
                slot.nextIdleTime = now + Random.Range(1.8f, 5.2f);
            }
        }

        public void SetCelebrationMode(bool celebrating)
        {
            celebrationMode = celebrating;
            currentReactionState = celebrating ? CrowdReactionState.CelebratingVictory : CrowdReactionState.Watching;
            if (celebrating)
                TriggerWaveReaction(0.92f, cheerStrong: true);
            else
            {
                for (int i = 0; i < spectators.Count; i++)
                    spectators[i].lod?.SetFarCheering(false);
            }
        }

        /// <summary>
        /// Immediately refreshes LOD tiers around the active camera (useful right after scene load or cinematic cut).
        /// </summary>
        public void ForceRefreshLods()
        {
            EvaluateCrowdLods();
        }

        private void Update()
        {
            if (spectators.Count == 0)
                return;

            // Scalable quality check: adjust near/medium budget gently to protect frame rate
            smoothedDeltaTime = Mathf.Lerp(smoothedDeltaTime, Time.unscaledDeltaTime, 0.08f);
            if (smoothedDeltaTime > 0.028f) // < 35 fps
            {
                maxNearSpectators = 14;
                maxMediumSpectators = 38;
                nearDistanceSqr = 24f * 24f;
                mediumDistanceSqr = 44f * 44f;
            }
            else if (smoothedDeltaTime < 0.018f) // > 55 fps
            {
                maxNearSpectators = 22;
                maxMediumSpectators = 56;
                nearDistanceSqr = 30f * 30f;
                mediumDistanceSqr = 52f * 52f;
            }

            // Re-evaluate LODs every 6 frames (~10x/sec) to avoid per-frame overhead
            lodFrameCounter++;
            if (lodFrameCounter >= 6)
            {
                lodFrameCounter = 0;
                EvaluateCrowdLods();
            }

            // Shared staggered reaction updates (only ~16 spectators processed per frame)
            int batch = Mathf.Min(16, spectators.Count);
            float now = Time.time;

            for (int n = 0; n < batch; n++)
            {
                updateCursor = (updateCursor + 1) % spectators.Count;
                var slot = spectators[updateCursor];
                if (now < slot.nextIdleTime)
                    continue;

                if (slot.lod != null && slot.lod.CurrentTier == CrowdSpectatorLod.LodTier.Far)
                {
                    slot.lod.SetFarCheering(celebrationMode || (currentReactionState == CrowdReactionState.Cheering && Random.value < 0.55f));
                    slot.nextIdleTime = now + Random.Range(2.5f, 6.5f);
                    continue;
                }

                if (slot.animator == null || !slot.animator.enabled)
                    continue;

                if (celebrationMode)
                {
                    slot.animator.SetTrigger(Random.value > 0.3f ? WaveHash : PointHash);
                    slot.nextIdleTime = now + Random.Range(1.4f, 3.2f);
                }
                else
                {
                    float r = Random.value;
                    int trig = r < 0.38f ? TalkHash : (r < 0.68f ? PointHash : (r < 0.88f ? WaveHash : LookAroundHash));
                    slot.animator.SetTrigger(trig);
                    slot.nextIdleTime = now + Random.Range(3.2f, 8.8f);
                }
            }
        }

        private void EvaluateCrowdLods()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;

            // Compute distance & hemisphere visibility
            for (int i = 0; i < spectators.Count; i++)
            {
                var slot = spectators[i];
                Vector3 toSpec = slot.position - camPos;
                float dSqr = toSpec.sqrMagnitude;
                slot.distSqr = dSqr;
                // Spectators within 12m count as in-front regardless, otherwise check camera hemisphere
                slot.inFront = dSqr < 144f || Vector3.Dot(camFwd, toSpec) > -0.15f * Mathf.Sqrt(dSqr);
            }

            // Count closest visible Near and Medium candidates using lightweight threshold pass
            int nearCount = 0;
            int mediumCount = 0;

            // Pass 1a: Closest inner ring (< 20m) always gets Near priority
            const float innerNearSqr = 20f * 20f;
            for (int i = 0; i < spectators.Count; i++)
            {
                var slot = spectators[i];
                if (slot.lod == null) continue;
                if (slot.inFront && slot.distSqr <= innerNearSqr && nearCount < maxNearSpectators)
                {
                    slot.lod.ApplyTier(CrowdSpectatorLod.LodTier.Near);
                    nearCount++;
                }
            }

            // Pass 1b: Assign remaining Near (< 30m), Medium (< 52m), and Far
            for (int i = 0; i < spectators.Count; i++)
            {
                var slot = spectators[i];
                if (slot.lod == null) continue;
                if (slot.inFront && slot.distSqr <= innerNearSqr) continue;

                if (slot.inFront && slot.distSqr <= nearDistanceSqr && nearCount < maxNearSpectators)
                {
                    slot.lod.ApplyTier(CrowdSpectatorLod.LodTier.Near);
                    nearCount++;
                }
                else if (slot.inFront && slot.distSqr <= mediumDistanceSqr && mediumCount < maxMediumSpectators)
                {
                    slot.lod.ApplyTier(CrowdSpectatorLod.LodTier.Medium);
                    mediumCount++;
                }
                else
                {
                    slot.lod.ApplyTier(CrowdSpectatorLod.LodTier.Far);
                }
            }
        }
    }
}
