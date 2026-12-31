using System;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>How somebody stands for a while and turns meanwhile.</summary>
    internal static class Waits
    {
        /// <summary>So many seconds one stands whose path is over.</summary>
        public const float AT_END = 5f;

        private const double TICKS_IN_SECOND = 10;

        // About three years: a number of ticks that can be reckoned with.
        private const double LONGEST = 1e9;

        /// <summary>Lets him stand, and turn to a yaw.</summary>
        /// <param name="now">This tick of the level.</param>
        /// <param name="yaw">Null to stay as he is.</param>
        public static void Begin(WalkState walk, long now, double seconds, float? yaw)
        {
            double ticks = double.IsNaN(seconds) ? 0 : Math.Round(seconds * TICKS_IN_SECOND);
            walk.StandsUntil = now + (long)Math.Clamp(ticks, 1, LONGEST);
            walk.TurnsTo = yaw;
        }

        /// <summary>His wait is over, and does not count as done.</summary>
        public static void BreakOff(WalkState walk)
        {
            walk.StandsUntil = 0;
            walk.TurnsTo = null;
        }

        /// <summary>His wait is over, and counts as done.</summary>
        public static void Finish(WalkState walk)
        {
            BreakOff(walk);
            walk.Finished++;
        }

        /// <summary>A tick of his wait. When it is over he is told, and shows again how he moves.</summary>
        /// <returns>
        /// Whether it was one of his turn. When he faces that way already it is one tick too, in which he turns by nothing.
        /// </returns>
        public static bool GoOn(Entity who, long now)
        {
            WalkState walk = who.Walk;
            if (now >= walk.StandsUntil)
            {
                Finish(walk);
                who.Animation.Clear();
                return false;
            }

            if (walk.TurnsTo == null)
            {
                return false;
            }

            if (Turns.Toward(who, walk.TurnsTo.Value))
            {
                walk.TurnsTo = null;
            }

            return true;
        }
    }
}
