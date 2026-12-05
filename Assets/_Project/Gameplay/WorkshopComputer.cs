using ITGI.Core;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Physical 3D Workshop Computer Desk. Aiming shows "[E] Use Workshop PC" and pressing E
    /// opens the Storybook PC Terminal (Order Parts + Client Jobs) with auto-unlocked cursor.
    /// </summary>
    public class WorkshopComputer : MonoBehaviour, IWorkshopInteractable
    {
        [SerializeField] private AudioClip computerOpenSfx;
        [SerializeField] private string defaultTab = "shop";

        public Transform Transform => transform;

        public void Configure(AudioClip openSfx, string initialTab = "shop")
        {
            computerOpenSfx = openSfx;
            defaultTab = string.IsNullOrEmpty(initialTab) ? "shop" : initialTab;
        }

        public bool CanInteract(WorkshopController controller)
        {
            return controller != null &&
                   controller.CurrentMode == WorkshopMode.Build &&
                   !controller.IsAnyModalOpen;
        }

        public string GetInteractPrompt(WorkshopController controller)
        {
            return "[E] เปิดคอมพิวเตอร์โรงรถ";
        }

        public bool IsWarningPrompt(WorkshopController controller)
        {
            return false;
        }

        public void Interact(WorkshopController controller)
        {
            if (!CanInteract(controller))
            {
                return;
            }

            controller.OpenWorkshopComputer(computerOpenSfx, defaultTab);
        }
    }
}
