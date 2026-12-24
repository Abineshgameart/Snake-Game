using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Insets a full-stretch RectTransform to the device safe area so UI content stays clear of notches,
    /// cutouts and rounded corners in both portrait and landscape. Optional padding (in canvas units) is
    /// added on top of the safe-area inset.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class SafeAreaFitter : MonoBehaviour
    {
        [Header("Extra Padding (canvas units)")]
        [SerializeField, Min(0f)] private float paddingLeft;
        [SerializeField, Min(0f)] private float paddingRight;
        [SerializeField, Min(0f)] private float paddingBottom;
        [SerializeField, Min(0f)] private float paddingTop;

        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            CacheRect();
        }

        private void OnEnable()
        {
            CacheRect();
            Apply();
        }

        private void Update()
        {
            if (lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height || lastSafeArea != Screen.safeArea)
            {
                Apply();
            }
        }

        private void CacheRect()
        {
            if (rectTransform == null)
            {
                rectTransform = (RectTransform)transform;
            }
        }

        private void Apply()
        {
            CacheRect();
            int screenWidth = Mathf.Max(1, Screen.width);
            int screenHeight = Mathf.Max(1, Screen.height);
            Rect safeArea = Screen.safeArea;
            if (safeArea.width <= 0f || safeArea.height <= 0f)
            {
                safeArea = new Rect(0f, 0f, screenWidth, screenHeight);
            }

            rectTransform.anchorMin = new Vector2(safeArea.xMin / screenWidth, safeArea.yMin / screenHeight);
            rectTransform.anchorMax = new Vector2(safeArea.xMax / screenWidth, safeArea.yMax / screenHeight);
            rectTransform.offsetMin = new Vector2(Mathf.Max(0f, paddingLeft), Mathf.Max(0f, paddingBottom));
            rectTransform.offsetMax = new Vector2(-Mathf.Max(0f, paddingRight), -Mathf.Max(0f, paddingTop));

            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(screenWidth, screenHeight);
        }
    }
}
