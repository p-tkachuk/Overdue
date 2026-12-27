using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// The size of a bar of figures, and how it is shaded from its top to its end: from the rim to the middle, and over
    /// the colour between back to the rim.
    /// </summary>
    internal static class BarBands
    {
        public const int WIDTH = 90;
        public const int HEIGHT = 12;

        // The rows that have the middle and the colour between.
        private const int MIDDLE = 4;
        private const int BETWEEN = 9;

        /// <summary>Paints a piece of a bar, as high as the bar. What would have no size is left out.</summary>
        /// <param name="y">The top of the bar.</param>
        public static void Paint(List<Cutout> to, int left, int right, int y, in BarShade shade)
        {
            if (left < right)
            {
                Add(to, new Vector2(left, y), new Vector2(right, y + MIDDLE), shade.Rim, shade.Middle);
                Add(to, new Vector2(left, y + MIDDLE), new Vector2(right, y + BETWEEN), shade.Middle, shade.Between);
                Add(to, new Vector2(left, y + BETWEEN), new Vector2(right, y + HEIGHT), shade.Between, shade.Rim);
            }
        }

        private static void Add(List<Cutout> to, Vector2 from, Vector2 end, in Vector4 atTop, in Vector4 atEnd) =>
            to.Add(new Cutout(
                null, new CutoutCorner(from, atTop), new CutoutCorner(new Vector2(end.X, from.Y), atTop),
                new CutoutCorner(end, atEnd), new CutoutCorner(new Vector2(from.X, end.Y), atEnd), Vector2.Zero,
                Vector2.Zero));
    }
}
