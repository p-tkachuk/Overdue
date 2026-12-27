using System;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Makes the figures of monsters, as strong as their records say for the level of the story.</summary>
    internal sealed class MonsterMembers
    {
        private const string LEVEL = "level";
        private const string LEVEL_ABOVE_STORY = "level_adjust";
        private const string BLOWS_IT_STANDS = "hp_boss_hits";
        private const string HEALTH_FACTOR = "hp_multiplier";

        // Between these a level is that goes by the story's.
        private const int LOWEST_LEVEL = 1;
        private const int HIGHEST_LEVEL = 99;

        private readonly IMembers members;

        public MonsterMembers(IMembers members)
        {
            this.members = members;
        }

        /// <param name="storyLevel">It can have a fraction.</param>
        public Member Make(GameRecord record, float storyLevel)
        {
            int level = LevelOf(record, storyLevel);
            float health = Math.Max(HealthOf(record, level, storyLevel), 1f);
            return new Member(record.Name)
            {
                Level = level,
                Attributes = members.AttributesAt(record.Name, level),
                MostHealth = health,
                Health = health,
            };
        }

        private static int LevelOf(GameRecord record, float storyLevel)
        {
            int level = (int)storyLevel;
            return record.Has(LEVEL_ABOVE_STORY)
                ? Math.Min(Math.Max(level + record.Whole(LEVEL_ABOVE_STORY), LOWEST_LEVEL), HIGHEST_LEVEL)
                : record.Whole(LEVEL, level);
        }

        private static float HealthOf(GameRecord record, int level, float storyLevel)
        {
            if (record.Has(BLOWS_IT_STANDS))
            {
                // Blows of the party, who are taken to be as far as the story is.
                return (float)(record.Number(BLOWS_IT_STANDS) * LevelCurves.PartyHarm(storyLevel));
            }

            float health = LevelCurves.Health(level);
            return record.Has(HEALTH_FACTOR)
                ? MathF.Truncate((float)((double)health * record.Number(HEALTH_FACTOR))) : health;
        }
    }
}
