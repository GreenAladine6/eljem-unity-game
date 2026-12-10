using UnityEngine;

namespace ElJem.Characters.Timeline
{
    /// <summary>
    /// Marks a GameObject (NPC group, lighting setup, architecture layer, or prop)
    /// as belonging to a specific historical period so HistoricalTimelineManager
    /// can toggle it cleanly during flashbacks without replacing the whole scene.
    /// </summary>
    public class TimelineObjectToggle : MonoBehaviour
    {
        [SerializeField] private HistoricalPeriod activeInPeriod = HistoricalPeriod.Modern2026;
        [SerializeField] private bool hideInsteadOfDisable = false;

        private Renderer[] _cachedRenderers;
        private Collider[] _cachedColliders;

        public HistoricalPeriod ActiveInPeriod => activeInPeriod;

        public void SetActiveInPeriod(HistoricalPeriod period)
        {
            activeInPeriod = period;
        }

        private void Awake()
        {
            if (hideInsteadOfDisable)
            {
                _cachedRenderers = GetComponentsInChildren<Renderer>(true);
                _cachedColliders = GetComponentsInChildren<Collider>(true);
            }
        }

        public void SetPeriodState(HistoricalPeriod currentPeriod)
        {
            bool shouldBeActive = currentPeriod == activeInPeriod;

            if (!hideInsteadOfDisable)
            {
                if (gameObject.activeSelf != shouldBeActive)
                    gameObject.SetActive(shouldBeActive);
                return;
            }

            if (_cachedRenderers == null)
                _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            if (_cachedColliders == null)
                _cachedColliders = GetComponentsInChildren<Collider>(true);

            foreach (var r in _cachedRenderers)
            {
                if (r != null) r.enabled = shouldBeActive;
            }
            foreach (var c in _cachedColliders)
            {
                if (c != null) c.enabled = shouldBeActive;
            }
        }
    }
}
