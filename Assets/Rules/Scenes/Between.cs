using System;
using System.Numerics;

namespace Overdue.Scenes
{
    /// <summary>
    /// What lies between two values, a share of the way from the one to the other. At the end it is the other one
    /// exactly, and between two that are the same it is always the same.
    /// </summary>
    internal static class Between
    {
        private const float FULL_TURN = 360f;

        public static float Numbers(float from, float to, float share) =>
            share >= 1f ? to : from + (to - from) * share;

        public static Vector3 Places(Vector3 from, Vector3 to, float share) =>
            share >= 1f ? to : from + (to - from) * share;

        public static Vector4 Colors(in Vector4 from, in Vector4 to, float share) => new Vector4(
            Numbers(from.X, to.X, share), Numbers(from.Y, to.Y, share), Numbers(from.Z, to.Z, share),
            Numbers(from.W, to.W, share));

        /// <summary>Pitch, yaw and roll in degrees, each by the shorter way round.</summary>
        public static Vector3 Angles(Vector3 from, Vector3 to, float share) => new Vector3(
            Angle(from.X, to.X, share), Angle(from.Y, to.Y, share), Angle(from.Z, to.Z, share));

        private static float Angle(float from, float to, float share) =>
            from + (float)Math.IEEERemainder(to - from, FULL_TURN) * share;
    }
}
