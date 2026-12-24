using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SnakeGame
{
    /// <summary>
    /// Translates touch swipes (and mouse drags for editor/desktop testing) into discrete grid
    /// directions. Uses the primary touch only, ignores movement until a DPI-scaled threshold is
    /// crossed, and re-anchors after each successful swipe so turns can be chained in one drag.
    /// </summary>
    public class SwipeInput : MonoBehaviour
    {
        [Header("Swipe Detection")]
        [SerializeField, Tooltip("Minimum swipe distance in device-independent pixels (dp) before a direction is sent.")]
        [Min(1f)] private float swipeThresholdDp = 40f;

        [SerializeField, Tooltip("Also accept mouse drags as swipes. Touch is always supported; this only helps testing on desktop.")]
        private bool enableMouseDrag = true;

        private Vector2 swipeAnchor;
        private bool isTracking;
        private bool trackingTouch;
        private bool inputEnabled;

        /// <summary>Raised when a swipe crosses the threshold. The direction is in grid space.</summary>
        public event Action<Vector2Int> DirectionRequested;

        /// <summary>When false, touch and mouse drags are ignored and any in-progress gesture is reset.</summary>
        public bool InputEnabled
        {
            get { return inputEnabled; }
            set
            {
                inputEnabled = value;
                if (!inputEnabled)
                {
                    ResetInput();
                }
            }
        }

        /// <summary>Current swipe distance threshold in screen pixels, scaled by display DPI.</summary>
        public float SwipeThresholdPixels
        {
            get
            {
                float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
                float pixels = swipeThresholdDp * dpi / 160f;
                float minSide = Mathf.Min(Screen.width, Screen.height);
                return Mathf.Clamp(pixels, 24f, Mathf.Max(24f, minSide * 0.2f));
            }
        }

        /// <summary>Clears any in-progress gesture without disabling input.</summary>
        public void ResetInput()
        {
            isTracking = false;
            trackingTouch = false;
        }

        private void Update()
        {
            if (!inputEnabled)
            {
                ResetInput();
                return;
            }

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                TouchControl primaryTouch = touchscreen.primaryTouch;
                if (primaryTouch.press.wasPressedThisFrame)
                {
                    BeginTracking(primaryTouch.position.ReadValue(), true);
                    return;
                }

                if (primaryTouch.press.isPressed)
                {
                    UpdateTracking(primaryTouch.position.ReadValue());
                    return;
                }

                if (primaryTouch.press.wasReleasedThisFrame)
                {
                    EndTracking();
                    return;
                }
            }

            if (!enableMouseDrag)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginTracking(mouse.position.ReadValue(), false);
                return;
            }

            if (mouse.leftButton.isPressed)
            {
                if (!trackingTouch)
                {
                    UpdateTracking(mouse.position.ReadValue());
                }

                return;
            }

            if (mouse.leftButton.wasReleasedThisFrame && !trackingTouch)
            {
                EndTracking();
            }
        }

        private void BeginTracking(Vector2 screenPosition, bool isTouch)
        {
            swipeAnchor = screenPosition;
            isTracking = true;
            trackingTouch = isTouch;
        }

        private void UpdateTracking(Vector2 screenPosition)
        {
            if (!isTracking)
            {
                return;
            }

            Vector2 delta = screenPosition - swipeAnchor;
            float threshold = SwipeThresholdPixels;
            if (delta.sqrMagnitude < threshold * threshold)
            {
                return;
            }

            Vector2Int direction;
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            {
                direction = delta.x > 0f ? Vector2Int.right : Vector2Int.left;
            }
            else
            {
                direction = delta.y > 0f ? Vector2Int.up : Vector2Int.down;
            }

            // Re-anchor so another swipe can be started without lifting the finger.
            swipeAnchor = screenPosition;

            Action<Vector2Int> handler = DirectionRequested;
            if (handler != null)
            {
                handler(direction);
            }
        }

        private void EndTracking()
        {
            isTracking = false;
            trackingTouch = false;
        }
    }
}
