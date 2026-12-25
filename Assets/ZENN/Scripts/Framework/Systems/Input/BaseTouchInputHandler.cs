/*
 * BaseTouchInputHandler: tracks one finger that starts in a screen zone and off the UI.
 * - The finger stays tracked until lifted, even if it leaves the zone.
 * - InputVector is this frame's movement in screen widths, and is also set on the release frame.
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ZENN.Systems
{
    public abstract class BaseTouchInputHandler : MonoBehaviour
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        private const int NoTouch = 0;

        //---------------------------Public API-------------------------------
        public bool IsDragging => trackedTouchId != NoTouch;
        public Vector2 InputVector { get; private set; }

        //---------------------------Inspector Configuration------------------------------
        [Header("Screen Split Settings")]
        [Range(0.1f, 0.9f)]
        [SerializeField] protected float splitThresholdY = 0.5f;

        //---------------------------Runtime State-------------------------------
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private int trackedTouchId = NoTouch;
        private Vector2 lastPosition;

        //=============================================================================================
        // Unity Lifecycle Methods
        //=============================================================================================
        protected virtual void Update()
        {
            InputVector = Vector2.zero;

            Touchscreen screen = Touchscreen.current;
            if (screen == null)
            {
                trackedTouchId = NoTouch;
                return;
            }

            if (IsDragging) FollowTouch(screen);
            else TryClaimTouch(screen);
        }

        protected virtual void OnDisable()
        {
            trackedTouchId = NoTouch;
            InputVector = Vector2.zero;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================
        protected abstract bool IsInMyZone(float normalizedY);

        //---------------------------Tracking-------------------------------
        private void TryClaimTouch(Touchscreen screen)
        {
            foreach (var touch in screen.touches)
            {
                if (!touch.press.wasPressedThisFrame) continue;

                Vector2 start = touch.startPosition.ReadValue();
                if (!IsInMyZone(start.y / Screen.height) || IsOverUI(start)) continue;

                trackedTouchId = touch.touchId.ReadValue();
                lastPosition = start;
                return;
            }
        }

        private void FollowTouch(Touchscreen screen)
        {
            foreach (var touch in screen.touches)
            {
                if (touch.touchId.ReadValue() != trackedTouchId) continue;

                Vector2 position = touch.position.ReadValue();
                InputVector = (position - lastPosition) / Screen.width;
                lastPosition = position;

                TouchPhase phase = touch.phase.ReadValue();
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    trackedTouchId = NoTouch;
                }
                return;
            }

            trackedTouchId = NoTouch;
        }

        private bool IsOverUI(Vector2 position)
        {
            if (EventSystem.current == null) return false;

            var pointer = new PointerEventData(EventSystem.current) { position = position };
            EventSystem.current.RaycastAll(pointer, uiHits);
            return uiHits.Count > 0;
        }
    }
}