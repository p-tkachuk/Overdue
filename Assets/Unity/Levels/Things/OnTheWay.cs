using System.Numerics;
using Overdue.Levels;

namespace Overdue.Unity.Levels
{
    /// <summary>Where something in the level is between two ticks.</summary>
    internal static class OnTheWay
    {
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public static Vector3 PlaceOf(Entity entity, float share)
        {
            // What stands still is to be just where it stands, in every frame.
            Vector3 before = entity.PlaceBefore, next = entity.PlaceNext;
            return before == next ? next : Vector3.Lerp(before, next, share);
        }

        /// <summary>The same for its angles, each by its shorter way round.</summary>
        public static Vector3 AnglesOf(Entity entity, float share)
        {
            Vector3 before = entity.AnglesBefore, next = entity.AnglesNext;
            return before == next ? next : MapAngles.Between(before, next, share);
        }

        /// <summary>The same for how large it is along its own axes.</summary>
        public static Vector3 ScaleOf(Entity entity, float share)
        {
            Vector3 before = entity.ScaleBefore, now = entity.Look.Scale;
            return before == now ? now : Vector3.Lerp(before, now, share);
        }
    }
}
