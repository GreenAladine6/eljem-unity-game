using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElJem.Discovery
{
    [Serializable]
    public sealed class AncientObjectiveSpec
    {
        public string id;
        public string title;
        public string description;
    }

    /// <summary>
    /// Tracks optional exploration objectives in AncientExploration mode (Roman_ElJem.unity)
    /// without forcing combat or rigid linear order.
    /// </summary>
    public sealed class AncientExplorationManager : MonoBehaviour
    {
        public static AncientExplorationManager Instance { get; private set; }

        private readonly List<AncientObjectiveSpec> objectives = new List<AncientObjectiveSpec>
        {
            new AncientObjectiveSpec { id = "ANC_OBJ_ARENA", title = "Explore the Roman Arena", description = "Speak with Sextus Julius on the arena sand." },
            new AncientObjectiveSpec { id = "ANC_OBJ_CAVEA", title = "Discover Spectator Seating", description = "Speak with Cassius near the cavea stairs." },
            new AncientObjectiveSpec { id = "ANC_OBJ_HYPOGEUM", title = "Visit the Underground Galleries", description = "Descend the east stair to meet Felix in the hypogeum." },
            new AncientObjectiveSpec { id = "ANC_OBJ_WORKERS", title = "Meet the Arena Craftsmen", description = "Speak with Marcus Flavius near the western piers." },
            new AncientObjectiveSpec { id = "ANC_OBJ_DAILY_LIFE", title = "Learn About Roman Daily Life", description = "Speak with Lucius Sempronius or Quintus Aurelius in the arcades." },
            new AncientObjectiveSpec { id = "ANC_OBJ_OPERATIONS", title = "Discover Amphitheatre Operations", description = "Speak with Centurion Valerius at the eastern beast gate." }
        };

        private ElJemGameplayHud hud;

        public IReadOnlyList<AncientObjectiveSpec> Objectives => objectives;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(ElJemGameplayHud gameplayHud)
        {
            hud = gameplayHud;
            ElJemStoryState.OnAncientObjectivesChanged += RefreshHud;
            RefreshHud();
        }

        public void CompleteObjective(string objectiveId)
        {
            if (string.IsNullOrEmpty(objectiveId))
                return;

            ElJemStoryState story = ElJemStoryState.EnsureExists();
            if (story.RecordAncientObjective(objectiveId))
            {
                var spec = objectives.Find(o => o.id == objectiveId);
                if (spec != null)
                    hud?.ShowMilestoneBanner("INSIGHT: " + spec.title.ToUpperInvariant());
            }
            RefreshHud();
        }

        public void RefreshHud()
        {
            if (hud == null) return;
            ElJemStoryState story = ElJemStoryState.EnsureExists();
            int done = story.DiscoveredAncientObjectives.Count;
            int total = objectives.Count;

            string nextHint = "All 6 Ancient Thysdrus insights discovered!";
            for (int i = 0; i < objectives.Count; i++)
            {
                if (!story.DiscoveredAncientObjectives.Contains(objectives[i].id))
                {
                    nextHint = objectives[i].description;
                    break;
                }
            }

            hud.SetObjectiveText($"Ancient Thysdrus (238 AD) · Insights {done}/{total} · {nextHint}");
        }

        private void OnDestroy()
        {
            ElJemStoryState.OnAncientObjectivesChanged -= RefreshHud;
        }
    }

    public sealed class AncientStoryObjective : MonoBehaviour
    {
        [SerializeField] private string objectiveId;

        public void Configure(string id)
        {
            objectiveId = id;
        }

        public void NotifyCompleted()
        {
            if (!string.IsNullOrEmpty(objectiveId))
                AncientExplorationManager.Instance?.CompleteObjective(objectiveId);
        }
    }
}
