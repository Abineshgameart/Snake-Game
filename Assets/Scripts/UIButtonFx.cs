using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnakeGame
{
    /// <summary>
    /// Reusable hover/press feedback for UI buttons. Gently scales the button and optionally tints a
    /// graphic using unscaled time so it stays responsive regardless of Time.timeScale.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Scale Feedback")]
        [SerializeField, Tooltip("Scale multiplier while the pointer hovers over the button.")]
        private float hoverScale = 1.045f;

        [SerializeField, Tooltip("Scale multiplier while the button is being pressed.")]
        private float pressScale = 0.95f;

        [SerializeField, Tooltip("How quickly the button eases toward its target scale. Higher is snappier.")]
        [Min(1f)] private float responseSpeed = 20f;

        [Header("Tint Feedback (optional)")]
        [SerializeField, Tooltip("Graphic that receives the hover/press tint. Leave empty to skip tinting.")]
        private Graphic tintTarget;

        [SerializeField] private Color normalTint = Color.white;
        [SerializeField] private Color hoverTint = Color.white;
        [SerializeField] private Color pressTint = new Color(0.86f, 0.86f, 0.86f, 1f);

        private RectTransform rectTransform;
        private Button button;
        private Vector3 baseScale = Vector3.one;
        private bool hovered;
        private bool pressed;
        private float currentScale = 1f;
        private Color currentTint = Color.white;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            button = GetComponent<Button>();
            baseScale = transform.localScale;
            currentTint = normalTint;
            if (tintTarget != null)
            {
                tintTarget.color = normalTint;
            }
        }

        private void OnEnable()
        {
            hovered = false;
            pressed = false;
            currentScale = 1f;
            currentTint = normalTint;
            Apply();
        }

        private void OnDisable()
        {
            hovered = false;
            pressed = false;
            currentScale = 1f;
            if (rectTransform == null)
            {
                rectTransform = (RectTransform)transform;
                baseScale = Vector3.one;
            }

            rectTransform.localScale = baseScale;
            if (tintTarget != null)
            {
                tintTarget.color = normalTint;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsInteractable())
            {
                hovered = true;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsInteractable())
            {
                pressed = true;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        private bool IsInteractable()
        {
            return isActiveAndEnabled && (button == null || button.interactable);
        }

        private void Update()
        {
            bool usable = IsInteractable();
            if (!usable)
            {
                hovered = false;
                pressed = false;
            }

            float targetScale = 1f;
            Color targetTint = normalTint;
            if (usable && pressed)
            {
                targetScale = pressScale;
                targetTint = pressTint;
            }
            else if (usable && hovered)
            {
                targetScale = hoverScale;
                targetTint = hoverTint;
            }

            float blend = 1f - Mathf.Exp(-Mathf.Max(1f, responseSpeed) * Time.unscaledDeltaTime);
            currentScale = Mathf.Lerp(currentScale, targetScale, blend);
            currentTint = Color.Lerp(currentTint, targetTint, blend);
            if (Mathf.Abs(currentScale - targetScale) < 0.0005f)
            {
                currentScale = targetScale;
            }

            Apply();
        }

        private void Apply()
        {
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.localScale = baseScale * currentScale;
            if (tintTarget != null)
            {
                tintTarget.color = currentTint;
            }
        }
    }
}
