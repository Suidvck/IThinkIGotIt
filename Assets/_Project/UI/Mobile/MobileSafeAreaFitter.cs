using UnityEngine;

namespace ITGI.UI
{
    /// <summary>
    /// Fits a UI container RectTransform inside Screen.safeArea so touch controls
    /// stay clear of display notches, punch-holes, and bottom gesture bars.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MobileSafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(force: true);
        }

        private void OnEnable()
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }
            ApplySafeArea(force: true);
        }

        private void Update()
        {
            ApplySafeArea(force: false);
        }

        public void ApplySafeArea(bool force = false)
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
                if (rectTransform == null)
                {
                    return;
                }
            }

            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(width, height);
            ScreenOrientation orientation = Screen.orientation;

            if (!force &&
                safeArea == lastSafeArea &&
                screenSize == lastScreenSize &&
                orientation == lastOrientation)
            {
                return;
            }

            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            lastOrientation = orientation;

            Vector2 anchorMin = new Vector2(
                Mathf.Clamp01(safeArea.position.x / width),
                Mathf.Clamp01(safeArea.position.y / height));
            Vector2 anchorMax = new Vector2(
                Mathf.Clamp01((safeArea.position.x + safeArea.size.x) / width),
                Mathf.Clamp01((safeArea.position.y + safeArea.size.y) / height));

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
