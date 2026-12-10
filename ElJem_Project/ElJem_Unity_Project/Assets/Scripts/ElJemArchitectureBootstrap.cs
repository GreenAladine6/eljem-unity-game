using System.Collections.Generic;
using ElJem;
using ElJem.Characters.Interaction;
using ElJem.Characters.Data;
using ElJem.Characters.Timeline;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElJem.Characters.World
{
    /// <summary>
    /// Adds the existing Roman/present El Jem architecture to the character prototype scene.
    /// Architecture is built lazily on the first visit to each period and then controlled by
    /// the existing HistoricalTimelineManager.
    /// </summary>
    public sealed class ElJemArchitectureBootstrap : MonoBehaviour
    {
        public static ElJemArchitectureBootstrap Instance { get; private set; }
        private const string PresentPrefabPath = "ElJemPrefabs/PresentDay_ElJem";
        private const string RomanPrefabPath = "ElJemPrefabs/Roman_ElJem";
        private const string DiscoveryResourcePath = "ElJemDiscoveries/";

        private readonly Dictionary<HistoricalPeriod, ElJemSite> sites = new Dictionary<HistoricalPeriod, ElJemSite>();
        private HistoricalTimelineManager timeline;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallForElJemMainScene()
        {
            if (SceneManager.GetActiveScene().name != "ElJem_Main")
                return;

            if (FindFirstObjectByType<HistoricalTimelineManager>() == null ||
                FindFirstObjectByType<ElJemArchitectureBootstrap>() != null)
                return;

            var root = new GameObject("ElJem_RuntimeArchitecture");
            root.AddComponent<ElJemArchitectureBootstrap>();
            root.AddComponent<ElJem.Characters.Combat.CombatMissionManager>();
        }

        private void Start()
        {
            timeline = HistoricalTimelineManager.Instance;
            if (timeline == null)
            {
                Debug.LogError("El Jem architecture requires a HistoricalTimelineManager in ElJem_Main.");
                enabled = false;
                return;
            }

            timeline.OnPeriodChanged += HandlePeriodChanged;
            EnsureSite(timeline.CurrentPeriod);
        }

        private void OnDestroy()
        {
            if (timeline != null)
                timeline.OnPeriodChanged -= HandlePeriodChanged;
            if (Instance == this)
                Instance = null;
        }

        private void HandlePeriodChanged(HistoricalPeriod period)
        {
            EnsureSite(period);
        }

        private void EnsureSite(HistoricalPeriod period)
        {
            if (sites.ContainsKey(period))
                return;

            bool presentDay = period == HistoricalPeriod.Modern2026;
            string resourcePath = presentDay ? PresentPrefabPath : RomanPrefabPath;
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogError("Missing El Jem state prefab at Resources/" + resourcePath + ".");
                return;
            }

            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = presentDay ? "PresentDay_ElJem" : "Roman_ElJem";
            ElJemSite site = instance.GetComponent<ElJemSite>();
            if (site == null)
            {
                Debug.LogError("El Jem state prefab has no ElJemSite component: " + resourcePath);
                Destroy(instance);
                return;
            }

            TimelineObjectToggle toggle = instance.GetComponent<TimelineObjectToggle>();
            if (toggle == null)
                toggle = instance.AddComponent<TimelineObjectToggle>();
            toggle.SetActiveInPeriod(period);

            site.Prepare();
            if (site.destinations != null && site.destinations.Length > 0)
                site.ShowDestination(site.destinations[0]);
            toggle.SetPeriodState(timeline.CurrentPeriod);
            sites.Add(period, site);

            if (presentDay)
                AddPresentDiscoveries(site);

            Physics.SyncTransforms();
        }

        public ElJemSite EnsureSiteLoaded(HistoricalPeriod period)
        {
            EnsureSite(period);
            sites.TryGetValue(period, out ElJemSite site);
            return site;
        }

        public ElJemSite GetSite(HistoricalPeriod period)
        {
            sites.TryGetValue(period, out ElJemSite site);
            return site;
        }

        private static void AddPresentDiscoveries(ElJemSite site)
        {
            WalkDestination arena = FindDestination(site, "Arena");
            WalkDestination galleries = FindDestination(site, "Galleries");
            WalkDestination underground = FindDestination(site, "Underground");

            if (arena == null || galleries == null || underground == null)
            {
                Debug.LogError("The present El Jem model is missing one or more discovery anchors.");
                return;
            }

            Vector3 galleryForward = HorizontalDirection(galleries.facing);
            Vector3 arenaForward = HorizontalDirection(arena.facing);
            Vector3 arenaRight = Vector3.Cross(Vector3.up, arenaForward).normalized;

            AddDiscovery(site, "Architecture", galleries.floor + galleryForward * 1.5f);
            AddDiscovery(site, "Stands", galleries.floor + galleryForward * 7.0f);
            AddDiscovery(site, "Underground", underground.floor);
            AddDiscovery(site, "GladiatorialEquipment", arena.floor + arenaRight * 3.0f);
            AddDiscovery(site, "CentralArena", arena.floor - arenaRight * 3.0f);
        }

        private static WalkDestination FindDestination(ElJemSite site, string name)
        {
            foreach (WalkDestination destination in site.destinations)
                if (destination.name == name)
                    return destination;
            return null;
        }

        private static Vector3 HorizontalDirection(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
        }

        private static void AddDiscovery(ElJemSite site, string dataName, Vector3 position)
        {
            HistoricalObjectData data = Resources.Load<HistoricalObjectData>(DiscoveryResourcePath + "Discovery_" + dataName);
            if (data == null)
            {
                Debug.LogWarning("Missing El Jem discovery data: " + dataName);
                return;
            }

            var marker = new GameObject("Discovery_" + dataName);
            marker.transform.SetParent(site.transform, false);
            marker.transform.position = position + Vector3.up * 0.12f;
            var collider = marker.AddComponent<SphereCollider>();
            collider.radius = 1.0f;
            collider.isTrigger = true;
            marker.AddComponent<ArchaeologicalArtifactInteractable>().Configure(data);
        }
    }
}


