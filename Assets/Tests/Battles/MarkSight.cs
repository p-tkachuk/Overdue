using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What is seen of the patches of a frame along one line from the eye, with nothing but black behind them.
    /// </summary>
    internal readonly struct MarkSight
    {
        private const float NEARLY = 1e-4f;
        private const float WHITE = 255f;

        private MarkSight(Vector3 color, float cover)
        {
            Color = color;
            Cover = cover;
        }

        /// <summary>Red, green and blue, as they are seen on black.</summary>
        public Vector3 Color { get; }

        /// <summary>How much of what is behind is covered: 0 where nothing is.</summary>
        public float Cover { get; }

        /// <param name="through">A place through which the line goes, and on behind it.</param>
        public static MarkSight Along(IEnumerable<Patch> patches, Vector3 eye, Vector3 through)
        {
            Vector3 color = Vector3.Zero;
            float open = 1f;
            foreach (Patch patch in patches)
            {
                if (Meet(patch, patch.First, patch.Second, patch.Third, eye, through - eye, out Vector4 seen)
                    || Meet(patch, patch.First, patch.Third, patch.Fourth, eye, through - eye, out seen))
                {
                    color = Vector3.Lerp(color, new Vector3(seen.X, seen.Y, seen.Z), seen.W);
                    open *= 1f - seen.W;
                }
            }

            return new MarkSight(color, 1f - open);
        }

        public override string ToString() =>
            FormattableString.Invariant($"{Color.X:0.000} {Color.Y:0.000} {Color.Z:0.000}, covers {Cover:0.000}");

        private static bool Meet(
            in Patch patch, in PatchCorner one, in PatchCorner two, in PatchCorner three, Vector3 from, Vector3 way,
            out Vector4 seen)
        {
            seen = default;
            Vector3 second = two.Place - one.Place;
            Vector3 third = three.Place - one.Place;
            Vector3 across = Vector3.Cross(way, third);
            float size = Vector3.Dot(second, across);
            if (Math.Abs(size) < 1e-9f)
            {
                return false;
            }

            Vector3 start = from - one.Place;
            float ofTwo = Vector3.Dot(start, across) / size;
            Vector3 other = Vector3.Cross(start, second);
            float ofThree = Vector3.Dot(way, other) / size;
            bool isAhead = Vector3.Dot(third, other) / size > 0f;
            if (!isAhead || ofTwo < -NEARLY || ofThree < -NEARLY || ofTwo + ofThree > 1f + NEARLY)
            {
                return false;
            }

            float ofOne = 1f - ofTwo - ofThree;
            Vector2 part = one.Part * ofOne + two.Part * ofTwo + three.Part * ofThree;
            seen = patch.Color * PixelAt(patch.Paint.Picture, part);
            seen.W *= one.Alpha * ofOne + two.Alpha * ofTwo + three.Alpha * ofThree;
            return true;
        }

        // Between the middles of its pixels a picture goes over evenly; beyond the outermost they go on.
        private static Vector4 PixelAt(Picture picture, Vector2 part)
        {
            if (picture == null)
            {
                return Vector4.One;
            }

            float x = part.X * picture.Width - 0.5f;
            float y = part.Y * picture.Height - 0.5f;
            int left = (int)MathF.Floor(x);
            int top = (int)MathF.Floor(y);
            Vector4 above = Vector4.Lerp(Pixel(picture, left, top), Pixel(picture, left + 1, top), x - left);
            Vector4 below = Vector4.Lerp(Pixel(picture, left, top + 1), Pixel(picture, left + 1, top + 1), x - left);
            return Vector4.Lerp(above, below, y - top);
        }

        private static Vector4 Pixel(Picture picture, int x, int y)
        {
            int at = (Math.Clamp(y, 0, picture.Height - 1) * picture.Width + Math.Clamp(x, 0, picture.Width - 1))
                * Picture.PIXEL_SIZE;
            byte[] all = picture.Pixels;
            return new Vector4(all[at], all[at + 1], all[at + 2], all[at + 3]) / WHITE;
        }
    }
}
