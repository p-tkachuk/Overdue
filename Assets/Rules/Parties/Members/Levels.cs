using System;

namespace Overdue.Parties
{
    /// <summary>How much experience a level takes.</summary>
    internal static class Levels
    {
        public const int FIRST = 1;
        public const int LAST = 99;

        // From a level to the next it takes so much, times the level.
        private const int STEP = 1000;

        /// <summary>For a part of a level so much of the way to the next one.</summary>
        public static int ExperienceAt(double level)
        {
            double limited = Math.Max(FIRST, Math.Min(LAST, level));
            var whole = (int)limited;
            return (int)(STEP / 2 * whole * (whole - 1) + (limited - whole) * STEP * whole);
        }

        public static int At(int experience)
        {
            int level = FIRST;
            while (level < LAST && experience >= ExperienceAt(level + 1))
            {
                level++;
            }

            return level;
        }
    }
}
