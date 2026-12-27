using System;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>Reckons with angles in degrees, of which one can have many names.</summary>
    internal static class ViewAngles
    {
        public const double CIRCLE = 360.0;

        private const double HALF_CIRCLE = 180.0;
        private const double DEGREE = Math.PI / HALF_CIRCLE;

        /// <summary>The name of an angle nearest to 0. Of the two for half a circle it is the one below.</summary>
        public static double Name(double angle) => angle - CIRCLE * Math.Floor((angle + HALF_CIRCLE) / CIRCLE);

        /// <summary>Goes a share of the shorter way from the three angles of a view to those of another.</summary>
        public static Vector3 Turn(Vector3 from, Vector3 to, double share) => new Vector3(
            Turn(from.X, to.X, share), Turn(from.Y, to.Y, share), Turn(from.Z, to.Z, share));

        /// <summary>The yaw of a way; 0 for one that goes straight up or down.</summary>
        public static double YawOf(Vector3 way) =>
            // Without this a zero with a minus before it would give half a circle.
            way.X == 0f && way.Y == 0f ? 0.0 : Math.Atan2(way.Y, way.X) / DEGREE;

        /// <summary>The pitch, yaw and roll of one who looks along a way, and stands upright.</summary>
        public static Vector3 Of(Vector3 way)
        {
            double onGround = Math.Sqrt((double)way.X * way.X + (double)way.Y * way.Y);
            return new Vector3((float)(-Math.Atan2(way.Z, onGround) / DEGREE), (float)YawOf(way), 0f);
        }

        /// <summary>The way of length 1 that has a yaw and goes neither up nor down.</summary>
        public static Vector3 Along(double yaw) =>
            new Vector3((float)Math.Cos(yaw * DEGREE), (float)Math.Sin(yaw * DEGREE), 0f);

        private static float Turn(double from, double to, double share) =>
            (float)Name(from + Name(to - from) * share);
    }
}
