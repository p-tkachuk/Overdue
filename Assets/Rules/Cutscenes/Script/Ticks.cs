using System;

namespace Overdue.Cutscenes
{
    /// <summary>Seconds as whole ticks of the script's clock.</summary>
    internal static class Ticks
    {
        private const double A_SECOND = 10;
        private const double HALF = 0.5;

        /// <summary>More than any script lasts: eleven days. Keeps sums of ticks in range.</summary>
        private const double MOST = 10_000_000;

        /// <summary>The nearest tick; a half goes up.</summary>
        public static int Of(double seconds)
        {
            double ticks = Math.Floor(seconds * A_SECOND + HALF);
            return (int)Math.Max(-MOST, Math.Min(MOST, ticks));
        }
    }
}
