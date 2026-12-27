using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>The place that a control takes up for the pointer.</summary>
    internal static class ControlPlace
    {
        /// <summary>Whether a pixel is on it, one further to the right and down than it is large.</summary>
        /// <param name="height">How high it is for the player.</param>
        public static bool Encloses(this Control control, int height, Vector2 pixel) =>
            pixel.X >= control.X && pixel.X <= control.X + control.Width
            && pixel.Y >= control.Y && pixel.Y <= control.Y + height;
    }
}
