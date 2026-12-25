using System;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>How somebody stands for a while and turns meanwhile.</summary>
    internal static class Waits
    {
        private const double TICKS_IN_SECOND = 10;

        // About three years: a number of ticks that can be reckoned with.
        private const double LONGEST = 1e9;

        // In degrees a tick.
        private const float TURN = 25f;

        /// <summary>Lets him stand, and turn to a yaw.</summary>
        /// <param name="now">This tick of the level.</param>
        public static void Begin(WalkState walk, long now, double seconds, float? yaw)
        {
            walk.StandsUntil = now + (long)Math.Clamp(Math.Round(seconds * TICKS_IN_SECOND), 1, LONGEST);
            walk.TurnsTo = yaw;
        }

        /// <summary>A tick of his wait. When it is over he is told, and shows again how he moves.</summary>
        public static void GoOn(Entity who, long now)
        {
            WalkState walk = who.Walk;
            if (now >= walk.StandsUntil)
            {
                walk.StandsUntil = 0;
                walk.TurnsTo = null;
                walk.Finished++;
                who.Animation.Clear();
            }
            else if (walk.TurnsTo != null && who.Angles.Y != walk.TurnsTo.Value)
            {
                System.Numerics.Vector3 angles = who.Angles;
                angles.Y = Yaws.Turn(angles.Y, walk.TurnsTo.Value, TURN);
                who.MoveTo(who.Place, angles);
            }
        }
    }
}
