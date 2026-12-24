using System;
using System.Numerics;

namespace Overdue.Unity.Levels
{
    /// <summary>Pitch, yaw and roll in degrees, as the map's things and the eye have them.</summary>
    internal static class MapAngles
    {
        private const float RADIANS = MathF.PI / 180f;
        private const float HALF_ROUND = 180f;
        private const float ROUND = 360f;

        /// <summary>
        /// The turn that they stand for: by the roll about X first, then by the pitch about Y, then by the yaw about Z.
        /// </summary>
        public static Quaternion ToTurn(Vector3 angles) =>
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angles.Y * RADIANS)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitY, angles.X * RADIANS)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angles.Z * RADIANS);

        /// <summary>Angles on the way from some to others, each by its shorter way round.</summary>
        public static Vector3 Between(Vector3 from, Vector3 to, float share) => new Vector3(
            Between(from.X, to.X, share), Between(from.Y, to.Y, share), Between(from.Z, to.Z, share));

        private static float Between(float from, float to, float share)
        {
            float way = to - from;
            way -= MathF.Floor((way + HALF_ROUND) / ROUND) * ROUND;
            return from + way * share;
        }
    }
}
