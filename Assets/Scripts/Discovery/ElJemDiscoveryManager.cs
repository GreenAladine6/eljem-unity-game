using System;
using System.Collections.Generic;
using UnityEngine;
using ElJem.Audio;
using ElJem.Characters.Data;

namespace ElJem.Discovery
{
    /// <summary>
    /// Coordinates all Present-Day historical storytelling locations, non-linear exploration
    /// objectives, artifact counts, narrator location introductions, and progress persistence.
    /// </summary>
    public sealed class ElJemDiscoveryManager : MonoBehaviour
    {
        public static ElJemDiscoveryManager Instance { get; private set; }

        private readonly List<DiscoveryEntrySpec> locations = new List<DiscoveryEntrySpec>();
        private readonly Dictionary<string, DiscoveryEntrySpec> byId = new Dictionary<string, DiscoveryEntrySpec>(StringComparer.Ordinal);
        private readonly Dictionary<string, NPCStoryLocation> storyNpcs = new Dictionary<string, NPCStoryLocation>(StringComparer.Ordinal);

        private ElJemGameplayHud hud;
        private DiscoveryJournalUI journalUI;

        public IReadOnlyList<DiscoveryEntrySpec> Locations => locations;
        public int DiscoveredLocationCount => ElJemStoryState.EnsureExists().DiscoveredLocations.Count;
        public int TotalLocationCount => locations.Count;
        public int DiscoveredArtifactCount => ElJemStoryState.EnsureExists().DiscoveredArtifacts.Count;
        public int TotalArtifactCount => 3;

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
            locations.Clear();
            byId.Clear();
            storyNpcs.Clear();

            foreach (var spec in HistoricalDiscoveryCatalog.BuildPresentDayLocations())
            {
                locations.Add(spec);
                byId[spec.id] = spec;
            }

            journalUI = GetComponent<DiscoveryJournalUI>() ?? gameObject.AddComponent<DiscoveryJournalUI>();
            journalUI.Initialize(this);

            ElJemStoryState.OnDiscoveryProgressChanged += RefreshProgressUI;
            RefreshProgressUI();
        }

        public void RegisterStoryNpc(string locationId, NPCStoryLocation storyComp)
        {
            if (string.IsNullOrEmpty(locationId) || storyComp == null)
                return;

            storyNpcs[locationId] = storyComp;
            bool discovered = IsLocationDiscovered(locationId);
            string title = byId.TryGetValue(locationId, out var spec) ? spec.title : locationId;
            storyComp.Configure(locationId, title, discovered);
        }

        public bool IsLocationDiscovered(string locationId)
        {
            return ElJemStoryState.EnsureExists().DiscoveredLocations.Contains(locationId);
        }

        public DiscoveryEntrySpec GetSpec(string locationId)
        {
            return byId.TryGetValue(locationId, out var spec) ? spec : null;
        }

        public void NotifyLocationInteracted(string locationId)
        {
            // When talking begins, pause any ambient narrator monologue so the NPC takes focus.
            if (!string.IsNullOrEmpty(locationId))
                NarratorAudioController.Instance?.StopNarratorLine();
        }

        public void CompleteLocationDiscovery(string locationId)
        {
            if (string.IsNullOrEmpty(locationId))
                return;

            ElJemStoryState story = ElJemStoryState.EnsureExists();
            bool newlyDiscovered = story.RecordLocationDiscovered(locationId);

            if (storyNpcs.TryGetValue(locationId, out var npcComp) && npcComp != null)
                npcComp.SetDiscovered(true);

            if (newlyDiscovered && byId.TryGetValue(locationId, out var spec))
            {
                hud?.ShowMilestoneBanner($"DISCOVERED: {spec.title.ToUpperInvariant()}");
                if (!string.IsNullOrEmpty(spec.narratorVoiceKey))
                {
                    NarratorAudioController.Instance?.PlayNarratorClip(
                        spec.narratorVoiceKey,
                        spec.narratorSubtitle,
                        "Documentary Narrator");
                }
            }

            RefreshProgressUI();
            journalUI?.RefreshIfOpen();
        }

        public void RefreshProgressUI()
        {
            if (hud == null) return;

            ElJemStoryState story = ElJemStoryState.EnsureExists();
            int locs = story.DiscoveredLocations.Count;
            int totalLocs = Mathf.Max(1, locations.Count);
            int arts = story.DiscoveredArtifacts.Count;

            string phaseHint;
            if (story.Phase == ElJemStoryPhase.Mission_Complete)
            {
                phaseHint = $"Documentary Complete ({locs}/{totalLocs} sites · {arts}/3 artifacts) · Press [Tab] for Journal";
            }
            else if (story.Phase == ElJemStoryPhase.PresentDay_WalkToArena)
            {
                phaseHint = $"Descend to the Arena Portal (or explore {locs}/{totalLocs} sites) · [Tab] Journal";
            }
            else if (!story.HasSpokenToEntranceGuide)
            {
                phaseHint = $"Speak with Hassan at the West Entrance · Discoveries: {locs}/{totalLocs} · [Tab] Journal";
            }
            else
            {
                phaseHint = $"Explore El Jem ({locs}/{totalLocs} sites · {arts}/3 artifacts) · Speak with Hajj Amor in Cavea · [Tab] Journal";
            }

            hud.SetObjectiveText(phaseHint);
        }

        public Transform GetRecommendedObjectiveTarget(ElJemStoryPhase phase, Transform caveaElder, Transform arenaPortal)
        {
            ElJemStoryState story = ElJemStoryState.EnsureExists();
            if (phase == ElJemStoryPhase.PresentDay_WalkToArena)
                return arenaPortal;

            if (!story.HasSpokenToEntranceGuide && storyNpcs.TryGetValue("LOC_ENTRANCE", out var guide) && guide != null)
                return guide.transform;

            // Point toward next undiscovered landmark if available, otherwise Cavea Elder
            foreach (var spec in locations)
            {
                if (!story.DiscoveredLocations.Contains(spec.id) &&
                    spec.id != "LOC_CAVEA" &&
                    storyNpcs.TryGetValue(spec.id, out var npc) && npc != null)
                {
                    return npc.transform;
                }
            }

            return caveaElder;
        }

        private void OnDestroy()
        {
            ElJemStoryState.OnDiscoveryProgressChanged -= RefreshProgressUI;
        }
    }
}
