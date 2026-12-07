using ITGI.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Full-screen transparent touch pad beneath mobile buttons that captures a single finger
    /// (by pointerId) to rotate FPS / TPS orbit camera or free-rotate a carried part.
    /// Ensures its Graphic is never culled by GraphicRaycaster (cullTransparentMesh = false).
    /// </summary>
    public class MobileTouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private float sensitivityMultiplier = 1.0f;

        private int activePointerId = int.MinValue;

        public bool IsDragging => activePointerId != int.MinValue;
        public int ActivePointerId => activePointerId;

        private void Awake()
        {
            EnsureRaycastableSurface();
        }

        private void OnEnable()
        {
            EnsureRaycastableSurface();
        }

        private void OnDisable()
        {
            ResetLookPad();
        }

        public void EnsureRaycastableSurface()
        {
            Graphic graphic = GetComponent<Graphic>();
            if (graphic == null)
            {
                return;
            }

            graphic.raycastTarget = true;
            if (graphic.canvasRenderer != null)
            {
                graphic.canvasRenderer.cullTransparentMesh = false;
            }

            if (graphic.color.a <= 0.0001f)
            {
                graphic.color = new Color(graphic.color.r, graphic.color.g, graphic.color.b, 0.004f);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || activePointerId != int.MinValue)
            {
                return;
            }

            activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            if (eventData.delta.sqrMagnitude > 0f)
            {
                MobileInputBridge.AddLookDelta(eventData.delta * sensitivityMultiplier);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            ResetLookPad();
        }

        public void ResetLookPad()
        {
            activePointerId = int.MinValue;
        }
    }
}
