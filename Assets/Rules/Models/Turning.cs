using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>What angles in degrees mean: pitch, which is down, then yaw, which is to the left, and roll.</summary>
    internal static class Turning
    {
        /// <summary>What an angle in degrees is multiplied by.</summary>
        public const float DEGREE = MathF.PI / 180f;

        /// <summary>
        /// Turns by the roll first, then by the pitch, then by the yaw, each about an axis of the map.
        /// </summary>
        public static Quaternion Of(Vector3 angles)
        {
            // A positive roll takes the left side down.
            Quaternion roll = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -angles.Z * DEGREE);
            Quaternion pitch = Quaternion.CreateFromAxisAngle(Vector3.UnitY, angles.X * DEGREE);
            Quaternion yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angles.Y * DEGREE);
            return Quaternion.Concatenate(Quaternion.Concatenate(roll, pitch), yaw);
        }

        /// <summary>The way that one looks, 1 long.</summary>
        public static Vector3 Front(Vector3 angles) => Vector3.Transform(Vector3.UnitX, Of(angles));
    }
}
