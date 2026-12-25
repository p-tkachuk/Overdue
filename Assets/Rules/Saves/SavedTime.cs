using System;

namespace Overdue.Saves
{
    /// <summary>A save has many times in seconds of the level, and the level counts ticks.</summary>
    internal static class SavedTime
    {
        private const double TICKS_A_SECOND = 10;

        // Nobody gets there, and it can still be counted on from.
        private const double LAST_TICK = 1e18;

        /// <summary>The tick nearest to a time, at least 1; 0 for the time 0, which stands for none.</summary>
        public static long TickOf(float seconds) => seconds == 0f
            ? 0
            : (long)Math.Clamp(Math.Round(seconds * TICKS_A_SECOND, MidpointRounding.AwayFromZero), 1, LAST_TICK);
    }
}
