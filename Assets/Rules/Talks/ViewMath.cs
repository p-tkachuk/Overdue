using System;
using System.Numerics;

namespace Overdue.Talks
{
    /// <summary>Directions as a pitch and a yaw in degrees, where a pitch above 0 looks down.</summary>
    internal static class ViewMath
    {
        private const float HALF_TURN = 180f;
        private const float WHOLE_TURN = 360f;

        // Far beyond all that a level or a file has, and still a number that can be reckoned with.
        private const double MOST = 1e7;

        /// <summary>The direction, of length 1.</summary>
        public static Vector3 DirectionOf(float pitch, float yaw)
        {
            float down = pitch * MathF.PI / HALF_TURN;
            float left = yaw * MathF.PI / HALF_TURN;
            float flat = MathF.Cos(down);
            return new Vector3(flat * MathF.Cos(left), flat * MathF.Sin(left), -MathF.Sin(down));
        }

        /// <summary>The yaw of a direction of any length; 0 for one straight up or down.</summary>
        public static float YawOf(Vector3 direction) => direction.X == 0f && direction.Y == 0f
            ? 0f : MathF.Atan2(direction.Y, direction.X) * HALF_TURN / MathF.PI;

        /// <summary>The pitch of a direction of any length; 0 for one without any.</summary>
        public static float PitchOf(Vector3 direction)
        {
            float flat = MathF.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
            return direction == Vector3.Zero ? 0f : -MathF.Atan2(direction.Z, flat) * HALF_TURN / MathF.PI;
        }

        /// <summary>The angle that lies a share of the way from one to another, the shorter way round.</summary>
        public static float Between(float from, float to, float share) =>
            from + share * MathF.IEEERemainder(to - from, WHOLE_TURN);

        /// <summary>A number out of a line or a file, whatever stands there. What is none becomes 0.</summary>
        public static float Usable(double number) =>
            double.IsNaN(number) ? 0f : (float)Math.Clamp(number, -MOST, MOST);
    }
}
