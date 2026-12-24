using System;

namespace Overdue.Parties
{
    /// <summary>Keeps numbers where they may be, whatever a save has brought.</summary>
    internal static class Limits
    {
        /// <summary>The number, but not below 0 and not above the most.</summary>
        public static float Between(float number, float most) => Math.Max(0, Math.Min(most, number));

        public static int Between(int number, int most) => Math.Max(0, Math.Min(most, number));

        /// <summary>The sum of two amounts, or 0, or the largest number there is.</summary>
        public static int Sum(int one, int other) =>
            (int)Math.Max(0, Math.Min(int.MaxValue, (long)one + other));
    }
}
