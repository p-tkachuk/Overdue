using System;
using Overdue.Models;
using Overdue.Showing;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// The NPC viewer's eye, which circles a point: drag with the left or right button to turn round it, with the
    /// middle button (or Shift and the left) to move it, and the wheel to come nearer.
    /// </summary>
    internal sealed class OrbitCamera
    {
        // In degrees, from the bottom of the picture to its top.
        private const float HEIGHT_OF_VIEW = 70f;

        // The game tells the angle of view across a picture of this shape.
        private const float USUAL_ASPECT = 4f / 3f;

        private const float DEGREES_PER_PIXEL = 0.3f;
        private const float PITCH_LIMIT = 89f;
        private const float ZOOM_PER_NOTCH = 0.1f;
        // A notch of the wheel reads as 120 on Windows, as 1 elsewhere.
        private const float WHEEL_NOTCH = 120f;
        // In meters.
        private const float NEAREST = 0.1f;
        private const float FARTHEST = 60f;
        private const float AUTO_TURN_DEGREES_PER_SECOND = 30f;
        private const float FRAMED_DISTANCE_SHARE = 0.96f;

        private Vector3 target = new Vector3(0f, 0.9f, 0f);
        private float distance = 3f;
        private float yaw = 200f;
        private float pitch = 12f;
        private bool isDragging;

        /// <summary>Whether the view circles the point on its own.</summary>
        public bool AutoTurns { get; set; }

        /// <summary>Looks at a box in the map from where it is, far enough to see all of it.</summary>
        public void Frame(Box box)
        {
            target = MapSpace.ToUnityPosition((box.Lowest + box.Highest) / 2f);
            float radius = Mathf.Max(MapSpace.ToUnityLength((box.Highest - box.Lowest).Length()) / 2f, NEAREST);
            distance = Mathf.Clamp(
                radius / Mathf.Sin(HEIGHT_OF_VIEW / 2f * Mathf.Deg2Rad) * FRAMED_DISTANCE_SHARE, NEAREST, FARTHEST);
        }

        /// <summary>One frame of the mouse.</summary>
        /// <param name="isPointerTaken">Whether the pointer is over a panel, which then takes the mouse.</param>
        public void Follow(Mouse mouse, bool isShifted, bool isPointerTaken)
        {
            if (mouse != null)
            {
                Drag(mouse, isShifted, isPointerTaken);
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0f && !isPointerTaken)
                {
                    float notches = Mathf.Abs(wheel) >= WHEEL_NOTCH / 2f ? wheel / WHEEL_NOTCH : wheel;
                    distance = Mathf.Clamp(
                        distance * Mathf.Pow(1f - ZOOM_PER_NOTCH, notches), NEAREST, FARTHEST);
                }
            }

            if (AutoTurns && !isDragging)
            {
                yaw += AUTO_TURN_DEGREES_PER_SECOND * Time.unscaledDeltaTime;
            }
        }

        public Eye ToEye()
        {
            Vector3 place = target - Turn() * Vector3.forward * distance;
            float across = 2f * Mathf.Atan(HalfHeight() * USUAL_ASPECT) * Mathf.Rad2Deg;
            return new Eye(
                MapSpace.ToMapPosition(place),
                new System.Numerics.Vector3(pitch, MapSpace.ToUnityYaw(yaw) % 360f, 0f), across);
        }

        private void Drag(Mouse mouse, bool isShifted, bool isPointerTaken)
        {
            bool isAnyHeld = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            bool isAnyPressed = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame
                || mouse.middleButton.wasPressedThisFrame;

            // A drag belongs to where it began: one begun over the panel never turns the view.
            if (isAnyPressed)
            {
                isDragging = !isPointerTaken;
            }
            else if (!isAnyHeld)
            {
                isDragging = false;
            }

            if (!isDragging)
            {
                return;
            }

            Vector2 moved = mouse.delta.ReadValue();
            if (mouse.middleButton.isPressed || (isShifted && mouse.leftButton.isPressed))
            {
                // So that the point under the pointer stays under it, near enough.
                float perPixel = distance * 2f * HalfHeight() / Mathf.Max(Screen.height, 1);
                target -= Turn() * new Vector3(moved.x, moved.y, 0f) * perPixel;
            }
            else if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
            {
                yaw += moved.x * DEGREES_PER_PIXEL;
                pitch = Mathf.Clamp(pitch - moved.y * DEGREES_PER_PIXEL, -PITCH_LIMIT, PITCH_LIMIT);
            }
        }

        private Quaternion Turn() => Quaternion.Euler(pitch, yaw, 0f);

        // How far the view reaches up, one ahead.
        private static float HalfHeight() => Mathf.Tan(HEIGHT_OF_VIEW / 2f * Mathf.Deg2Rad);
    }
}
