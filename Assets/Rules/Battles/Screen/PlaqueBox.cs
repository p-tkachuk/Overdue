using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>Adds boxes without a picture. All places are on the screen.</summary>
    internal static class PlaqueBox
    {
        /// <summary>A box in one colour.</summary>
        public static void Add(List<Cutout> to, int x, int y, int width, int height, in Vector4 color) =>
            AddShaded(to, x, y, width, height, color, color);

        /// <summary>A box that is shaded evenly from its top to its foot.</summary>
        /// <param name="width">
        /// Below 0 it goes as far to the left of <paramref name="x"/> instead; with 0 there is nothing.
        /// </param>
        public static void AddShaded(
            List<Cutout> to, int x, int y, int width, int height, in Vector4 above, in Vector4 below)
        {
            if (width == 0)
            {
                return;
            }

            int left = width < 0 ? x + width : x, right = width < 0 ? x : x + width;
            to.Add(new Cutout(
                null, new CutoutCorner(new Vector2(left, y), above), new CutoutCorner(new Vector2(right, y), above),
                new CutoutCorner(new Vector2(right, y + height), below),
                new CutoutCorner(new Vector2(left, y + height), below), Vector2.Zero, Vector2.Zero));
        }
    }
}
