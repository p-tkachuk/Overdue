using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>Finds spots and characters by their names, and numbers for who comes into a battle.</summary>
    internal static class CourseNames
    {
        /// <summary>The first number for those who are not in the level yet.</summary>
        public const int FIRST_NUMBER = 128;

        private const string CLASS = "classname";
        private const string CHARACTER = "character_";

        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        /// <summary>The first spot of a name; null for none, and for an empty name.</summary>
        public static Spot SpotOf(
            Battle battle, string name, StringComparison comparison = StringComparison.OrdinalIgnoreCase) =>
            string.IsNullOrEmpty(name)
                ? null
                : battle.Spots.FirstOrDefault(
                    one => string.Equals(one.Block.Word(BlockWords.SPOT_NAME), name, comparison));

        /// <summary>A character in the level: the leader, one behind him, or anybody else. Null for none.</summary>
        public static Entity CharacterOf(Level level, string name)
        {
            string its = CHARACTER + name;
            return level.Companions.Prepend(level.Leader).Concat(level.Entities)
                .FirstOrDefault(one => one?.Words != null
                    && one.Words.TryGetValue(CLASS, out string word) && IsSame(word, its));
        }

        /// <summary>The number of a character's entity, or the next one that nobody has in the battle.</summary>
        public static int NumberOfCharacter(Battle battle, string name) =>
            FreeNumber(battle, CharacterOf(battle.Level, name)?.Number ?? FIRST_NUMBER);

        /// <summary>The first number, from one on, that neither a block of the layout nor a fighter has.</summary>
        public static int FreeNumber(Battle battle, int from)
        {
            var taken = new HashSet<int>(battle.Layout.Blocks.Select(one => one.Number)
                .Concat(battle.Fighters.Select(one => one.Number)));
            int number = from;
            while (taken.Contains(number))
            {
                number++;
            }

            return number;
        }
    }
}
