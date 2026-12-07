using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Multi-touch hold button isolated by pointerId for pedals, steering, continuous part rotation,
    /// horn, lights, and actuators. Provides crisp press visual feedback and safe release on disable.
    /// </summary>
    public class MobileHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Graphic targetGraphic;
        [SerializeField] private Color normalColor = CleanUITheme.ButtonSecondary;
        [SerializeField] private Color pressedColor = CleanUITheme.ButtonSecondaryPressed;
        [SerializeField] private float pressedScale = 0.94f;

        private int activePointerId = int.MinValue;
        private bool isHeld;

        public bool IsHeld => isHeld;
        public int ActivePointerId => activePointerId;
        public Color NormalColor => normalColor;
        public Graphic TargetGraphic => targetGraphic;

        public event Action<bool> HoldChanged;

        public void ConfigureColors(Graphic graphic, Color normal, Color pressed)
        {
            targetGraphic = graphic;
            normalColor = normal;
            pressedColor = pressed;
            ApplyVisualState();
        }

        private void Awake()
        {
            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Image>();
            }
            ApplyVisualState();
        }

        private void OnEnable()
        {
            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Image>();
            }
            ApplyVisualState();
        }

        private void Start()
        {
            ApplyVisualState();
        }

        private void OnDisable()
        {
            ForceRelease();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || activePointerId != int.MinValue)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            SetHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            ForceRelease();
        }

        public void ForceRelease()
        {
            activePointerId = int.MinValue;
            SetHeld(false);
        }

        private void SetHeld(bool held)
        {
            if (isHeld == held)
            {
                ApplyVisualState();
                return;
            }

            isHeld = held;
            ApplyVisualState();
            HoldChanged?.Invoke(isHeld);
        }

        private void ApplyVisualState()
        {
            if (targetGraphic != null)
            {
                targetGraphic.color = isHeld ? pressedColor : normalColor;
            }

            transform.localScale = isHeld ? Vector3.one * pressedScale : Vector3.one;
        }
    }
}
