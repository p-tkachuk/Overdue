using System;
using System.Numerics;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes how a door that turns goes on: as if it were in the midst of its way, as some choose their side anew when
    /// they begin.
    /// </summary>
    internal static class TurnWriter
    {
        private const double TICKS_A_SECOND = 10;

        // A tick that lacks no more than this is a whole one.
        private const double NEARLY = 0.001;

        // Nobody waits that long, and it can still be added to a tick.
        private const double MOST_TICKS = 1e15;

        /// <param name="rest">By how much it still has to turn, in degrees.</param>
        /// <param name="tick">The one that the level is in.</param>
        public static void Write(EntityChange change, Vector3 rest, long tick)
        {
            float speed = change.Saved.Numbers.Number(EntityPlaces.SPEED);
            long ticks = WholeTicks(rest.Length(), speed);
            Vector3 turning;
            if (ticks > 0)
            {
                turning = Vector3.Normalize(rest) * speed;
                change.Plan(tick + ticks, Deeds.DOOR_TURNS_ON);
            }
            else
            {
                // All that is left is done in a single tick.
                turning = rest * (float)TICKS_A_SECOND;
                change.Plan(tick + 1, Deeds.DOOR_TURNS_LAST);
            }

            change.Numbers.Three(EntityPlaces.TURNING, turning);
        }

        // How many ticks it turns at its full speed.
        private static long WholeTicks(double rest, double speed)
        {
            double ticks = speed > 0 ? rest * TICKS_A_SECOND / speed : 0;
            return (long)Math.Min(Math.Floor(ticks + NEARLY), MOST_TICKS);
        }
    }
}
