using System;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>Angles of pitch, yaw and roll in degrees, and the directions they stand for.</summary>
    internal static class Directions
    {
        private const double HALF_TURN = 180;
        private const float STRAIGHT_DOWN = 90f;

        public static double ToDegrees(double radians) => radians * HALF_TURN / Math.PI;

        public static double ToRadians(double degrees) => degrees * Math.PI / HALF_TURN;

        /// <summary>
        /// The pitch and yaw that look along a direction. No direction at all counts as straight down.
        /// </summary>
        public static Vector3 AnglesOf(Vector3 direction)
        {
            if (direction.X == 0f && direction.Y == 0f)
            {
                return new Vector3(direction.Z > 0f ? -STRAIGHT_DOWN : STRAIGHT_DOWN, 0f, 0f);
            }

            double level = Math.Sqrt((double)direction.X * direction.X + (double)direction.Y * direction.Y);
            return new Vector3(
                (float)-ToDegrees(Math.Atan2(direction.Z, level)),
                (float)ToDegrees(Math.Atan2(direction.Y, direction.X)),
                0f);
        }

        /// <summary>The direction, of length 1, that a pitch and yaw look along.</summary>
        public static Vector3 DirectionOf(Vector3 angles)
        {
            double pitch = ToRadians(angles.X);
            double yaw = ToRadians(angles.Y);
            return new Vector3(
                (float)(Math.Cos(pitch) * Math.Cos(yaw)),
                (float)(Math.Cos(pitch) * Math.Sin(yaw)),
                (float)-Math.Sin(pitch));
        }

        /// <summary>
        /// The directions ahead, right and up of somebody with these angles. A positive roll tips the right side down.
        /// </summary>
        public static void AxesOf(Vector3 angles, out Vector3 forward, out Vector3 right, out Vector3 up)
        {
            forward = DirectionOf(angles);
            double yaw = ToRadians(angles.Y);
            var levelRight = new Vector3((float)Math.Sin(yaw), (float)-Math.Cos(yaw), 0f);
            Vector3 levelUp = Vector3.Cross(levelRight, forward);

            double roll = ToRadians(angles.Z);
            var tipped = (float)Math.Sin(roll);
            var upright = (float)Math.Cos(roll);
            right = levelRight * upright - levelUp * tipped;
            up = levelUp * upright + levelRight * tipped;
        }
    }
}
