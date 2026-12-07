using UnityEngine;
using UnityEngine.EventSystems;

namespace ITGI.UI
{
    /// <summary>
    /// Multi-touch isolated 360-degree virtual joystick tracking a dedicated pointerId.
    /// Pushing past 0.85 magnitude engages sprint in PlayerFPSController.
    /// </summary>
    public class MobileVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform baseRect;
        [SerializeField] private RectTransform knobRect;
        [SerializeField] private float handleRadius = 72f;
        [SerializeField] private float deadZone = 0.08f;

        private int activePointerId = int.MinValue;
        private Vector2 currentValue = Vector2.zero;

        public Vector2 Value => currentValue;
        public bool IsActive => activePointerId != int.MinValue;
        public int ActivePointerId => activePointerId;

        public void Configure(RectTransform baseTransform, RectTransform knobTransform, float radius = 72f, float deadZoneThreshold = 0.08f)
        {
            baseRect = baseTransform;
            knobRect = knobTransform;
            handleRadius = Mathf.Max(16f, radius);
            deadZone = Mathf.Clamp(deadZoneThreshold, 0f, 0.4f);
            ResetJoystick();
        }

        private void Awake()
        {
            if (baseRect == null)
            {
                baseRect = transform as RectTransform;
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || activePointerId != int.MinValue)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            ResetJoystick();
        }

        public void ResetJoystick()
        {
            activePointerId = int.MinValue;
            currentValue = Vector2.zero;
            if (knobRect != null)
            {
                knobRect.anchoredPosition = Vector2.zero;
            }
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (baseRect == null)
            {
                return;
            }

            Camera uiCam = eventData.pressEventCamera ?? eventData.enterEventCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, eventData.position, uiCam, out Vector2 localPoint))
            {
                return;
            }

            Vector2 offsetFromCenter = localPoint - baseRect.rect.center;
            Vector2 clamped = Vector2.ClampMagnitude(offsetFromCenter, handleRadius);
            Vector2 normalized = clamped / handleRadius;

            if (normalized.magnitude < deadZone)
            {
                currentValue = Vector2.zero;
            }
            else
            {
                currentValue = Vector2.ClampMagnitude(normalized, 1f);
            }

            if (knobRect != null)
            {
                knobRect.anchoredPosition = clamped;
            }
        }
    }
}
