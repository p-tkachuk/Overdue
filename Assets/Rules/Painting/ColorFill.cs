using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Rectangles in one colour.</summary>
    internal static class ColorFill
    {
        /// <summary>Adds one. What would have no size is left out.</summary>
        public static void Add(List<Cutout> to, int left, int top, int right, int end, in Vector4 color)
        {
            if (left < right && top < end)
            {
                to.Add(new Cutout(new Vector2(left, top), new Vector2(right, end), color));
            }
        }
    }
}
