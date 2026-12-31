using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Tools.Inspection
{
    /// <summary>Where an entity is seen between two ticks.</summary>
    internal static class OnItsWay
    {
        private const float RADIANS = MathF.PI / 180f;
        private const float HALF_ROUND = 180f;
        private const float ROUND = 360f;

        /// <param name="share">How far the time is from the last tick to the next.</param>
        public static Vector3 PlaceOf(Entity entity, float share) => entity.PlaceBefore == entity.PlaceNext
            ? entity.PlaceNext : Vector3.Lerp(entity.PlaceBefore, entity.PlaceNext, share);

        /// <summary>Its angles, each by its shorter way round.</summary>
        public static Vector3 AnglesOf(Entity entity, float share)
        {
            Vector3 from = entity.AnglesBefore;
            Vector3 to = entity.AnglesNext;
            return from == to ? to : new Vector3(
                Between(from.X, to.X, share), Between(from.Y, to.Y, share), Between(from.Z, to.Z, share));
        }

        /// <summary>How large it is along its own axes.</summary>
        public static Vector3 ScaleOf(Entity entity, float share) => entity.ScaleBefore == entity.Look.Scale
            ? entity.Look.Scale : Vector3.Lerp(entity.ScaleBefore, entity.Look.Scale, share);

        /// <summary>The turn that angles stand for: by the roll first, then by the pitch, then by the yaw.</summary>
        public static Quaternion ToTurn(Vector3 angles) =>
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angles.Y * RADIANS)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitY, angles.X * RADIANS)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angles.Z * RADIANS);

        private static float Between(float from, float to, float share)
        {
            float way = to - from;
            way -= MathF.Floor((way + HALF_ROUND) / ROUND) * ROUND;
            return from + way * share;
        }
    }
}
