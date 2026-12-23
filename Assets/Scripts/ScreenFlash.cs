using UnityEngine;
using UnityEngine.UI;

namespace SnakeGame
{
    /// <summary>
    /// Full-screen UI overlay that briefly flashes a color and fades out using unscaled time.
    /// Never blocks pointer input.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ScreenFlash : MonoBehaviour
    {
        [Header("Flash Settings")]
        [SerializeField, Tooltip("Seconds taken for the flash to fade from full strength to invisible.")]
        [Min(0.05f)] private float fadeDuration = 0.3f;

        private Image image;
        private Color currentColor = Color.clear;
        private float alpha;

        private void Awake()
        {
            image = GetComponent<Image>();
            Clear();
        }

        /// <summary>Starts a flash. The color's alpha controls the initial flash strength.</summary>
        public void Flash(Color color)
        {
            if (image == null)
            {
                image = GetComponent<Image>();
            }

            if (image == null)
            {
                return;
            }

            currentColor = color;
            alpha = Mathf.Clamp01(color.a);
            Apply();
        }

        /// <summary>Immediately hides the flash.</summary>
        public void Clear()
        {
            if (image == null)
            {
                image = GetComponent<Image>();
            }

            if (image == null)
            {
                return;
            }

            currentColor = Color.clear;
            alpha = 0f;
            image.raycastTarget = false;
            Apply();
        }

        private void Update()
        {
            if (alpha <= 0f)
            {
                return;
            }

            alpha = Mathf.Max(0f, alpha - Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeDuration));
            Apply();
        }

        private void Apply()
        {
            if (image == null)
            {
                return;
            }

            image.color = new Color(currentColor.r, currentColor.g, currentColor.b, alpha);
        }
    }
}
