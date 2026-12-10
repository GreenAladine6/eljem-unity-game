using System.Collections.Generic;
using UnityEngine;
using ElJem.Characters.Data;

namespace ElJem.Characters.Interaction
{
    /// <summary>Tracks unique discoveries for this play session.</summary>
    public sealed class DiscoveryManager : MonoBehaviour
    {
        private static DiscoveryManager instance;
        private readonly HashSet<string> completed = new HashSet<string>();

        public static DiscoveryManager EnsureExists()
        {
            if (instance != null)
                return instance;
            instance = FindFirstObjectByType<DiscoveryManager>();
            if (instance == null)
                instance = new GameObject("DiscoveryManager").AddComponent<DiscoveryManager>();
            return instance;
        }

        public int CompletedCount => completed.Count;
        public bool IsCompleted(string objectId) => !string.IsNullOrEmpty(objectId) && completed.Contains(objectId);

        public void MarkCompleted(HistoricalObjectData data)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.objectId))
                return;
            if (completed.Add(data.objectId))
                Debug.Log("Discovery recorded: " + data.objectTitle + " (" + completed.Count + ")");
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}
