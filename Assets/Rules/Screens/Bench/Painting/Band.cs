using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// A broad line from one point to another, whose colour goes over from that of one end to that of the other.
    /// </summary>
    internal static class Band
    {
        private const double HALF_PIXEL = 0.5;

        /// <summary>
        /// Adds a band. One that leads straight up or down is not there, and a slanting one is a little less wide than
        /// it should be.
        /// </summary>
        /// <param name="from">A place in whole numbers, as the other.</param>
        /// <param name="half">How wide it is to either side.</param>
        public static void Add(
            List<Cutout> to, Vector2 from, Vector2 end, int half, in Vector4 fromColor, in Vector4 endColor)
        {
            Vector2 way = end - from;
            if (way.X == 0f)
            {
                return;
            }

            (Vector2 upper, Vector2 lower) = SidesOf(way, half);
            to.Add(new Cutout(
                null, new CutoutCorner(from + upper, fromColor), new CutoutCorner(end + upper, endColor),
                new CutoutCorner(end + lower, endColor), new CutoutCorner(from + lower, fromColor), Vector2.Zero,
                Vector2.Zero));
        }

        // How far its two sides are from its middle. It counts as leading to the right, so that the first is above.
        private static (Vector2 Upper, Vector2 Lower) SidesOf(Vector2 way, int half)
        {
            if (way.Y == 0f)
            {
                return (new Vector2(0f, -half), new Vector2(0f, half));
            }

            double slope = Math.Atan((double)way.Y / way.X);
            double across = Math.Sin(slope) * half, down = Math.Cos(slope) * half;
            float height = Whole(down - HALF_PIXEL);
            return (new Vector2(Whole(across + HALF_PIXEL), -height), new Vector2(-Whole(across - HALF_PIXEL), height));
        }

        // Towards 0.
        private static float Whole(double number) => (float)Math.Truncate(number);
    }
}
