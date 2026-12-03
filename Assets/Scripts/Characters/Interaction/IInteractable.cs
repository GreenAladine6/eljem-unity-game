using UnityEngine;

namespace ElJem.Characters.Interaction
{
    public enum InteractionType
    {
        TalkNPC = 0,
        InspectArtifact = 1,
        ReturnToPresent = 2
    }

    /// <summary>
    /// Common contract for all interactable NPCs and archaeological objects.
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        InteractionType InteractionType { get; }
        Transform LookTarget { get; }
        bool CanInteract(GameObject interactor);
        void Interact(PlayerInteractionController interactor);
    }
}
