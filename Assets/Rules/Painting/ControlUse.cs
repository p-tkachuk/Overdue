using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>What the player does with a control while it is painted.</summary>
    internal readonly struct ControlUse
    {
        /// <param name="pixel">Where the pointer is on it; null when he does not point at it.</param>
        /// <param name="held">Its scroll bar while the button of the mouse is held on it; null when it is not.</param>
        public ControlUse(bool hasKeys, bool isPressed, Vector2? pixel, HeldBar held)
        {
            HasKeys = hasKeys;
            IsPressed = isPressed;
            Pixel = pixel;
            Held = held;
        }

        public bool HasKeys { get; }

        /// <summary>Whether it is a button that looks pressed.</summary>
        public bool IsPressed { get; }

        public Vector2? Pixel { get; }

        public HeldBar Held { get; }

        public bool IsPointedAt => Pixel.HasValue;
    }
}
