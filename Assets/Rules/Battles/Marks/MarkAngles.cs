using System;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>Angles in degrees, and the time by which marks move.</summary>
    internal static class MarkAngles
    {
        private const double HALF_TURN = 180.0;

        // After so many seconds what moves by the time begins anew.
        private const double ROUND = 1000.0;

        public static double Sine(double degrees) => Math.Sin(ToRadians(degrees));

        public static double Cosine(double degrees) => Math.Cos(ToRadians(degrees));

        public static double Tangent(double degrees) => Math.Tan(ToRadians(degrees));

        /// <summary>The level direction of a yaw, 1 long.</summary>
        public static Vector3 Along(double yaw) => new Vector3((float)Cosine(yaw), (float)Sine(yaw), 0f);

        /// <summary>The seconds by which what turns or wanders goes.</summary>
        /// <param name="now">The game's time.</param>
        public static double TimeOf(double now) => now % ROUND;

        private static double ToRadians(double degrees) => degrees * Math.PI / HALF_TURN;
    }
}
