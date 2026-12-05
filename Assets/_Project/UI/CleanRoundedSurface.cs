using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Automatically applies a crisp SDF 9-slice rounded sprite and smooth Hover/Pressed
    /// button transitions from CleanUITheme both in the Unity Editor and in Standalone builds.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class CleanRoundedSurface : MonoBehaviour
    {
        [SerializeField] private CleanSurfaceKind surfaceKind = CleanSurfaceKind.GlassCard;
        [SerializeField] private bool overrideCustomColor;
        [SerializeField] private Color customColor = Color.white;

        private Image cachedImage;
        private Button cachedButton;

        public CleanSurfaceKind SurfaceKind => surfaceKind;

        private void OnEnable()
        {
            Apply();
        }

        public void SetStyle(CleanSurfaceKind kind)
        {
            surfaceKind = kind;
            overrideCustomColor = false;
            Apply();
        }

        public void SetStyleWithColor(CleanSurfaceKind kind, Color color)
        {
            surfaceKind = kind;
            overrideCustomColor = true;
            customColor = color;
            Apply();
        }

        public void Apply()
        {
            if (cachedImage == null) cachedImage = GetComponent<Image>();
            if (cachedImage == null) return;

            CleanUITheme.ApplyToImage(cachedImage, surfaceKind);
            if (overrideCustomColor)
            {
                cachedImage.color = customColor;
            }

            if (surfaceKind == CleanSurfaceKind.ButtonPrimary ||
                surfaceKind == CleanSurfaceKind.ButtonSecondary ||
                surfaceKind == CleanSurfaceKind.ButtonDanger ||
                surfaceKind == CleanSurfaceKind.ButtonSubtle)
            {
                if (cachedButton == null) cachedButton = GetComponent<Button>();
                if (cachedButton != null)
                {
                    CleanUITheme.ApplyButtonColors(cachedButton, surfaceKind);
                }
            }
        }
    }
}
