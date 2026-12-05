using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Contract for physical 3D objects inside the Workshop that the player can look at
    /// and interact with via [E] (3D part shelves, Workshop PC terminal, etc.).
    /// </summary>
    public interface IWorkshopInteractable
    {
        Transform Transform { get; }
        bool CanInteract(WorkshopController controller);
        string GetInteractPrompt(WorkshopController controller);
        bool IsWarningPrompt(WorkshopController controller);
        void Interact(WorkshopController controller);
    }
}
