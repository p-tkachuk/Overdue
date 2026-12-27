using System;

namespace Overdue.Battles
{
    /// <summary>What a level is worth in a battle.</summary>
    internal static class LevelCurves
    {
        private const float HUNDRED = 100f;

        // The levels from the first one to the one for which the curves were made.
        private const float SPAN = 39f;

        // What there is at level 1 of what there would be in a straight line, and what comes with the span.
        private const double AT_FIRST = 0.1;
        private const double MORE_HEALTH = 0.9;
        private const double MORE_HARM = 0.1;

        // How many blows of the party a monster of their level stands, turned over: MORE / (FEWER + level).
        private const double BLOWS_OVER = 11.90708;
        private const double BLOWS_FROM = 7.628319;

        // A level more or less changes the odds less and less, up to half as much again or down to half.
        private const float HALF = 0.5f;
        private const float MOST_ODDS = 1.5f;

        /// <summary>The health of a monster of a level, which can have a fraction. A whole number.</summary>
        /// <remarks>
        /// The numbers in between are rounded to a float each: where the result is cut, one more or less goes by that,
        /// and it is multiplied for some monsters.
        /// </remarks>
        public static float Health(float level)
        {
            float straight = MathF.Truncate((float)((double)HUNDRED * level));
            float share = (float)(((double)level - 1.0) / SPAN);
            float part = (float)(AT_FIRST + MORE_HEALTH * share);
            return MathF.Truncate((float)((double)straight * part));
        }

        /// <summary>The harm of a blow of one of the party, by his level alone.</summary>
        public static double PartyHarm(float level) => Health(level) * BLOWS_OVER / (BLOWS_FROM + level);

        /// <summary>The harm of a blow of anybody else against one of the same level.</summary>
        public static double MonsterHarm(int level)
        {
            double share = (level - 1) / (double)SPAN;
            return HUNDRED * level * (AT_FIRST + MORE_HARM * share * share);
        }

        /// <summary>
        /// By what the difference of the levels multiplies the chance and the harm of a blow. It does so for everybody
        /// but the party.
        /// </summary>
        public static float Odds(Fighter by, Fighter at)
        {
            int above = by.Member.Level - at.Member.Level;
            float less = HALF / (Math.Abs(above) / 2f + 1f);
            return above >= 0 ? MOST_ODDS - less : HALF + less;
        }
    }
}
