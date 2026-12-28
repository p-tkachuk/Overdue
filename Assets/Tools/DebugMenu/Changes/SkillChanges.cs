using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>What somebody can do in battles and in the world.</summary>
    internal sealed class SkillChanges
    {
        private const string TYPE = "type", BATTLE_SKILL = "battleskill", OWNER = "owner", COST = "bouge_cost";
        private const string WORLD_NAME = "WorldSkillName";

        // As the data calls them, in the order of the texts with their names.
        private static readonly string[] WORLD =
        {
            "picklock", "yammer", "comptalk", "analyze", "tractor", "throwloonie", "ragemight",
        };

        private readonly PlayedStory play;

        public SkillChanges(PlayedStory play) => this.play = play;

        /// <summary>How many skills for the world there are.</summary>
        public static int WorldCount => WORLD.Length;

        /// <summary>The battle skills of a character, known or not, in the order of what they cost.</summary>
        public IReadOnlyList<GameRecord> Of(string name) => play.Records.All
            .Where(one => one.Is(TYPE, BATTLE_SKILL) && one.Is(OWNER, name))
            .OrderBy(CostOf).ThenBy(one => one.Name, StringComparer.OrdinalIgnoreCase).ToArray();

        /// <summary>The bouge that a battle skill takes.</summary>
        public static int CostOf(GameRecord skill) => skill.Whole(COST);

        public static bool Knows(Member member, GameRecord skill) =>
            member.Skills.Any(one => PlayedStory.IsSame(one, skill.Name));

        /// <summary>Has a character know one of their battle skills, or not know it any more.</summary>
        public string Set(Member member, GameRecord skill, bool isKnown)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            if (isKnown)
            {
                return Knows(member, skill) || play.Members.Learn(play.Party, skill.Name)
                    ? null : $"{member.Name} could not learn {skill.Name}.";
            }

            // The rules have only whoever is in the party forget something.
            foreach (string known in member.Skills.Where(one => PlayedStory.IsSame(one, skill.Name)).ToArray())
            {
                member.Skills.Remove(known);
            }

            play.Members.WorkOut(member);
            return null;
        }

        /// <summary>What the game calls a skill for the world.</summary>
        /// <param name="number">From 0 on.</param>
        public string WorldNameOf(int number) => play.Texts.Text(WORLD_NAME + number);

        /// <summary>The level of a skill for the world; 0 for one that somebody does not have.</summary>
        public static int WorldLevelOf(Member member, int number) => (int)(member.WorldSkill(WORLD[number])?.Level ?? 0f);

        /// <summary>Sets that level. At 0 the skill is gone.</summary>
        public static void SetWorldLevel(Member member, int number, int level)
        {
            WorldSkill skill = member.WorldSkill(WORLD[number]);
            if (level <= 0)
            {
                member.WorldSkills.Remove(skill);
            }
            else if (skill == null)
            {
                member.WorldSkills.Add(new WorldSkill(WORLD[number], level));
            }
            else
            {
                skill.Level = level;
            }
        }
    }
}
