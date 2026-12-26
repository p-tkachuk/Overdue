using System;
using Overdue.Parties;

namespace Overdue.Mystech
{
    /// <summary>The grades of spells: from which strength each one begins, and with which amount.</summary>
    internal sealed class SpellGrades
    {
        public const int MOST = 6;

        // One more than there are grades: the last one grows towards it.
        private const int STEPS = MOST + 1;

        private const string STRENGTHS = "Mystech Effect Energy Levels";
        private const string STRENGTH = "output_";
        private const string AMOUNTS = "Mystech Damage Balance";
        private const string LEVEL_NAME = "damage_";
        private const string LEVEL = "masterlevel";

        // The health of a monster is its level times a number. That is the first of these at level 1, and it grows
        // evenly by the second one in so many levels.
        private const double FIRST_HEALTH = 10.0;
        private const double MORE_HEALTH = 30.0;
        private const double OVER_LEVELS = 13.0;

        private readonly EvenGrowth amounts;

        private SpellGrades(EvenGrowth amounts)
        {
            this.amounts = amounts;
        }

        /// <returns>Null when the data does not have all of it.</returns>
        public static SpellGrades Read(IGameRecords records)
        {
            GameRecord strengths = records.Find(STRENGTHS);
            GameRecord levels = records.Find(AMOUNTS);
            var steps = new double[STEPS];
            var values = new double[STEPS];
            for (int at = 0; at < STEPS; at++)
            {
                int strength = strengths?.Whole(STRENGTH + (at + 1)) ?? 0;
                int level = records.Find(levels?.Text(LEVEL_NAME + (at + 1)))?.Whole(LEVEL) ?? 0;
                if (strength <= 0 || level <= 0)
                {
                    return null;
                }

                steps[at] = strength;
                values[at] = HealthOf(level);
            }

            return new SpellGrades(new EvenGrowth(steps, values));
        }

        /// <summary>From 1 to 6.</summary>
        public int Of(int strength) => Math.Clamp(amounts.LastReached(strength) + 1, 1, MOST);

        /// <summary>How much a spell does before chance and its target change that.</summary>
        public double AmountOf(int strength) => amounts.At(strength);

        // It is divided last, so that what comes out whole is not a little less.
        private static double HealthOf(int level) =>
            Math.Floor(level * (FIRST_HEALTH * OVER_LEVELS + MORE_HEALTH * (level - 1.0)) / OVER_LEVELS);
    }
}
