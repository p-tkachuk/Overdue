using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Particles
{
    /// <summary>Where somebody is drawn between two ticks.</summary>
    internal static class Drawn
    {
        private const float FULL_TURN = 360f;

        /// <param name="share">How far the time is from the last tick to the next.</param>
        public static Vector3 PlaceOf(Entity entity, float share) =>
            Vector3.Lerp(entity.PlaceBefore, entity.PlaceNext, share);

        /// <summary>Pitch, yaw and roll, each on the shorter way round.</summary>
        public static Vector3 AnglesOf(Entity entity, float share)
        {
            Vector3 before = entity.AnglesBefore;
            Vector3 way = entity.AnglesNext - before;
            return before + share * new Vector3(Shorter(way.X), Shorter(way.Y), Shorter(way.Z));
        }

        /// <summary>How large its model is along its own axes.</summary>
        public static Vector3 ScaleOf(Entity entity, float share) =>
            Vector3.Lerp(entity.ScaleBefore, entity.Look.Scale, share);

        private static float Shorter(float way) => way - FULL_TURN * MathF.Round(way / FULL_TURN);
    }
}
