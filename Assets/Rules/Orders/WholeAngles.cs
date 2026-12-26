using System;
using System.Numerics;

namespace Overdue.Orders
{
    /// <summary>The angles that look along a way, in whole degrees and written as the game writes them.</summary>
    internal static class WholeAngles
    {
        private const double DEGREES = 180.0 / Math.PI;
        private const int WHOLE_TURN = 360;

        private static readonly Vector3 STRAIGHT_UP = new Vector3(-90f, 0f, 0f);
        private static readonly Vector3 STRAIGHT_DOWN = new Vector3(-270f, 0f, 0f);

        /// <summary>
        /// The pitch, from 0 down to -359, the yaw, from 0 up to 359, and a roll of 0. A way of no length is taken for
        /// one straight down.
        /// </summary>
        public static Vector3 Of(Vector3 way)
        {
            if (way.X == 0f && way.Y == 0f)
            {
                return way.Z > 0f ? STRAIGHT_UP : STRAIGHT_DOWN;
            }

            double overGround = Math.Sqrt((double)way.X * way.X + (double)way.Y * way.Y);
            int rise = Whole(Math.Atan2(way.Z, overGround));
            return new Vector3(-rise, Whole(Math.Atan2(way.Y, way.X)), 0f);
        }

        // Cut towards 0, and then lifted over it.
        private static int Whole(double radians)
        {
            int degrees = WholeNumber.Of(radians * DEGREES);
            return degrees < 0 ? degrees + WHOLE_TURN : degrees;
        }
    }
}
