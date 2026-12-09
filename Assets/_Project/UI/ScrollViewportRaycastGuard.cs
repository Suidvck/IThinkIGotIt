using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Ensures a ScrollRect Viewport Image keeps tiny non-zero alpha, raycastTarget=true, and
    /// cullTransparentMesh=false so touch/mouse dragging works everywhere inside the viewport.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class ScrollViewportRaycastGuard : MonoBehaviour
    {
        private Image cachedImage;

        private void Awake()
        {
            Enforce();
        }

        private void OnEnable()
        {
            Enforce();
        }

        public void Enforce()
        {
            if (cachedImage == null)
            {
                cachedImage = GetComponent<Image>();
            }

            if (cachedImage == null)
            {
                return;
            }

            Color c = cachedImage.color;
            if (c.a < 0.004f)
            {
                cachedImage.color = new Color(c.r, c.g, c.b, 0.004f);
            }

            cachedImage.raycastTarget = true;
            if (cachedImage.canvasRenderer != null)
            {
                cachedImage.canvasRenderer.cullTransparentMesh = false;
            }
        }
    }
}
