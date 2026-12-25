using System;

namespace Overdue.Movers
{
    /// <summary>What a tick makes of the seconds that the map writes.</summary>
    internal static class Pace
    {
        /// <summary>For what the map gives no speed: units or degrees in a second.</summary>
        public const double USUAL_SPEED = 100;

        private const double TICKS_IN_A_SECOND = 10;

        /// <summary>How far something gets in a tick that goes so far in a second.</summary>
        public static float InATick(double speed) => (float)(Math.Abs(speed) / TICKS_IN_A_SECOND);

        /// <summary>How many ticks a time takes; one at least.</summary>
        public static long Ticks(double seconds) => Math.Max(1, (long)Math.Round(seconds * TICKS_IN_A_SECOND));
    }
}
