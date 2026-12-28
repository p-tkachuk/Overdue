using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Finds out which colour the boxes and triangles without a picture give a pixel, however they are put together.
    /// </summary>
    internal static class PlaqueCanvas
    {
        private const float HALF = 0.5f;
        private const float NEAR = 0.0001f;

        /// <summary>The colour that lies on top at a pixel, with its alpha; null for none.</summary>
        public static Vector4? At(IEnumerable<Cutout> all, int x, int y)
        {
            Vector4? found = null;
            var pixel = new Vector2(x + HALF, y + HALF);
            foreach (Cutout one in all)
            {
                found = In(one.First, one.Second, one.Third, pixel) ?? In(one.First, one.Third, one.Fourth, pixel)
                    ?? found;
            }

            return found;
        }

        /// <summary>Such as "FF8000", without the alpha.</summary>
        public static string Hex(in Vector4 color) => string.Concat(Whole(color.X), Whole(color.Y), Whole(color.Z));

        private static string Whole(float part) =>
            ((int)System.Math.Round(part * byte.MaxValue)).ToString("X2", CultureInfo.InvariantCulture);

        // By the shares of the three corners.
        private static Vector4? In(in CutoutCorner one, in CutoutCorner two, in CutoutCorner three, Vector2 pixel)
        {
            float all = Area(one.Place, two.Place, three.Place);
            if (System.Math.Abs(all) < NEAR)
            {
                return null;
            }

            float first = Area(pixel, two.Place, three.Place) / all, second = Area(one.Place, pixel, three.Place) / all;
            float third = 1f - first - second;
            return first < -NEAR || second < -NEAR || third < -NEAR
                ? (Vector4?)null
                : one.Color * first + two.Color * second + three.Color * third;
        }

        private static float Area(Vector2 one, Vector2 two, Vector2 three) =>
            (two.X - one.X) * (three.Y - one.Y) - (three.X - one.X) * (two.Y - one.Y);
    }
}
