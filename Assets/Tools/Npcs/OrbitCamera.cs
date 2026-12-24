using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// The NPC viewer's camera, which circles a point: drag with the left or right button to turn round it, with the
    /// middle button (or Shift and the left) to move it, and the wheel to come nearer.
    /// </summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        private const float DEGREES_PER_PIXEL = 0.3f;
        private const float PITCH_LIMIT = 89f;
        private const float ZOOM_PER_NOTCH = 0.1f;
        // A notch of the wheel reads as 120 on Windows, as 1 elsewhere.
        private const float WHEEL_NOTCH = 120f;
        private const float NEAREST = 0.1f;
        private const float FARTHEST = 60f;
        private const float AUTO_TURN_DEGREES_PER_SECOND = 30f;
        private const float FRAMED_DISTANCE_SHARE = 1.6f;

        private Vector3 target;
        private float distance = 3f;
        private float yaw = 200f;
        private float pitch = 12f;
        private bool isDragging;

        /// <summary>Whether the pointer is over the panel, which then takes the mouse; left unset, it never is.</summary>
        public Func<bool> IsPointerTaken { get; set; }

        /// <summary>Whether the view circles the point on its own.</summary>
        public bool AutoTurns { get; set; }

        /// <summary>Looks at a box from in front of it and far enough to see all of it.</summary>
        public void Frame(Bounds box)
        {
            target = box.center;
            float radius = Mathf.Max(box.extents.magnitude, NEAREST);
            Camera shown = GetComponent<Camera>();
            float halfAngle = (shown != null ? shown.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad;
            distance = Mathf.Clamp(radius / Mathf.Sin(halfAngle) * FRAMED_DISTANCE_SHARE * 0.6f, NEAREST, FARTHEST);
            Place();
        }

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            bool isOverPanel = IsPointerTaken?.Invoke() ?? false;
            if (mouse != null)
            {
                bool isAnyHeld = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                bool isAnyPressed = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame
                    || mouse.middleButton.wasPressedThisFrame;
                // A drag belongs to where it began: one begun over the panel never turns the view.
                if (isAnyPressed)
                {
                    isDragging = !isOverPanel;
                }
                else if (!isAnyHeld)
                {
                    isDragging = false;
                }

                Vector2 moved = mouse.delta.ReadValue();
                bool isShifted = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                if (isDragging && (mouse.middleButton.isPressed || (isShifted && mouse.leftButton.isPressed)))
                {
                    // So that the point under the pointer stays under it, near enough.
                    float perPixel = distance * 2f * Mathf.Tan(GetComponent<Camera>().fieldOfView * 0.5f * Mathf.Deg2Rad)
                        / Mathf.Max(Screen.height, 1);
                    target -= (transform.right * moved.x + transform.up * moved.y) * perPixel;
                }
                else if (isDragging && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
                {
                    yaw += moved.x * DEGREES_PER_PIXEL;
                    pitch = Mathf.Clamp(pitch - moved.y * DEGREES_PER_PIXEL, -PITCH_LIMIT, PITCH_LIMIT);
                }

                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0f && !isOverPanel)
                {
                    float notches = Mathf.Abs(wheel) >= WHEEL_NOTCH * 0.5f ? wheel / WHEEL_NOTCH : wheel;
                    distance = Mathf.Clamp(distance * Mathf.Pow(1f - ZOOM_PER_NOTCH, notches), NEAREST, FARTHEST);
                }
            }

            if (AutoTurns && !isDragging)
            {
                yaw += AUTO_TURN_DEGREES_PER_SECOND * Time.unscaledDeltaTime;
            }

            Place();
        }

        private void Place()
        {
            Quaternion turn = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target - turn * Vector3.forward * distance, turn);
        }
    }
}
