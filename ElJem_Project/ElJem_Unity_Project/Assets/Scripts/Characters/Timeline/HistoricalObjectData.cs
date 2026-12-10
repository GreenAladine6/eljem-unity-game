using UnityEngine;

namespace ElJem.Characters.Data
{
    /// <summary>
    /// Represents a discoverable archaeological artifact in Modern El Jem (2026)
    /// that triggers an inspection and a historical flashback to Roman Thysdrus (238 AD).
    /// </summary>
    [CreateAssetMenu(fileName = "NewHistoricalObject", menuName = "El Jem/Timeline/Historical Object")]
    public class HistoricalObjectData : ScriptableObject
    {
        [Header("Artifact Identification")]
        public string objectId;
        public string objectTitle;
        public string dateEstimate = "c. 238 AD (Gordian Revolt Era)";
        [TextArea(3, 6)] public string archaeologicalDescription;

        [Header("Flashback Scene Configuration")]
    [Tooltip("Only the central arena discovery should enable the playable Roman mission.")]
    public bool triggersFlashback = false;
        public string flashbackTitle = "Thysdrus — 238 AD";
        [TextArea(2, 4)] public string flashbackSubtitle = "Experience the amphitheatre during the height of Roman Africa Proconsularis.";
        [Tooltip("Optional additive Unity scene name under Assets/Scenes/Flashbacks/. Leave empty to switch in-place using TimelineObjectToggles.")]
        public string additiveFlashbackSceneName;
        [Tooltip("Optional named Transform tag or GameObject name for the player's spawn point during this flashback.")]
        public string flashbackSpawnPointName;
        [Tooltip("Optional recommended duration in seconds before showing a prompt to return (0 = manual return anytime).")]
        public float suggestedSceneDuration = 0f;

        [Header("Animation")]
        public bool useCrouchInspect = false;
    }
}
