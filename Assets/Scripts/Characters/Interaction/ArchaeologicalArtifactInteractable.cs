using UnityEngine;
using ElJem.Characters.Data;
using ElJem.Characters.Dialogue;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.Interaction
{
    /// <summary>
    /// Interactable archaeological artifact in Modern El Jem (2026).
    /// Triggering interaction plays the player's inspect/pickup animation, displays
    /// historical context, and initiates a flashback to Roman Thysdrus (238 AD).
    /// </summary>
    public class ArchaeologicalArtifactInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private HistoricalObjectData objectData;
        [SerializeField] private Transform inspectLookPoint;

        public HistoricalObjectData ObjectData => objectData;
        public string InteractionPrompt => objectData != null ? $"Inspect {objectData.objectTitle}" : "Inspect Artifact";
        public InteractionType InteractionType => InteractionType.InspectArtifact;
        public Transform LookTarget => inspectLookPoint != null ? inspectLookPoint : transform;

        private void Awake()
        {
            if (inspectLookPoint == null)
                inspectLookPoint = transform;
        }

        public bool CanInteract(GameObject interactor)
        {
            if (objectData == null)
                return false;

            if (HistoricalTimelineManager.Instance != null)
                return HistoricalTimelineManager.Instance.CurrentPeriod == HistoricalPeriod.Modern2026
                       && !HistoricalTimelineManager.Instance.IsTransitioning;

            return true;
        }

        public void Interact(PlayerInteractionController interactor)
        {
            if (interactor != null && interactor.PlayerController != null)
            {
                string trigger = (objectData != null && objectData.useCrouchInspect) ? "PickUp" : "Inspect";
                interactor.PlayerController.TriggerAnimation(trigger);
            }

            var ui = DialogueUIController.EnsureExists();
            if (objectData != null)
                ElJemStoryState.EnsureExists().RecordArtifactDiscovered(objectData.objectId);

            ui.ShowArtifactInspection(objectData,
                onEnterFlashback: () =>
                {
                    if (interactor != null)
                        interactor.EndActiveInteraction();

                    if (HistoricalTimelineManager.Instance != null)
                    {
                        HistoricalTimelineManager.Instance.StartFlashback(objectData);
                    }
                    else if (interactor != null)
                    {
                        ElJemStoryState.EnsureExists().BeginRomanFlashbackFromCavea(
                            interactor.transform.position,
                            interactor.transform.rotation);
                    }
                },
                onCloseOnly: () =>
                {
                    if (interactor != null)
                        interactor.EndActiveInteraction();
                });
        }

        public void Configure(HistoricalObjectData data)
        {
            objectData = data;
        }
    }
}
