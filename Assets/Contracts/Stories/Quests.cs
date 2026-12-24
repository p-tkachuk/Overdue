using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Stories
{
    /// <summary>The quests that the party was given. Written by the parts Shops and Saves; read by everybody.</summary>
    public sealed class Quests
    {
        /// <summary>In the order in which they were given, done ones too.</summary>
        public IList<Quest> All { get; } = new List<Quest>();

        /// <summary>The quest of a name, which counts without case; null for one that was not given.</summary>
        public Quest Find(string name) =>
            All.FirstOrDefault(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    public sealed class Quest
    {
        public Quest(string name) => Name = name;

        /// <summary>The name of its record in the game's data.</summary>
        public string Name { get; }

        public bool IsDone { get; set; }

        /// <summary>The names of the quests that are parts of it, in the order in which they were given.</summary>
        public IList<string> Parts { get; } = new List<string>();
    }

    /// <summary>
    /// What experience is worth in the part of the story that is played: so much that the party gains the levels that
    /// the game's authors wanted there. Written by the parts Shops and Saves; read by Battles. New, it is what the game
    /// starts with.
    /// </summary>
    public sealed class LevelWorth
    {
        /// <summary>The name of the record that says so; null before there was one.</summary>
        public string Name { get; set; }

        /// <summary>The level that monsters go by.</summary>
        public float Master { get; set; } = 1f;

        /// <summary>How many levels are to be gained.</summary>
        public float Levels { get; set; } = 1f;

        /// <summary>The experience that they take.</summary>
        public float Experience { get; set; } = 1000f;

        /// <summary>Which part of that battles give, from 0 to 1. Quests give the rest.</summary>
        public float BattlesPart { get; set; } = 1f;

        /// <summary>The sum of the monsters' shares.</summary>
        public float MonsterShares { get; set; } = 10f;

        /// <summary>The sum of the quests' shares.</summary>
        public float QuestShares { get; set; }

        /// <summary>The experience for one share of a monster.</summary>
        public float PerMonsterShare { get; set; } = 100f;

        /// <summary>The experience for one share of a quest.</summary>
        public float PerQuestShare { get; set; }

        /// <summary>What a save had about it that no part understands, written back as it was. Null for none.</summary>
        public byte[] Unread { get; set; }
    }

    /// <summary>A battle that has been fought. Written by the parts Dialogs, Battles and Saves.</summary>
    public sealed class FoughtBattle
    {
        public FoughtBattle(string name, bool isRepeated)
        {
            Name = name;
            IsRepeated = isRepeated;
        }

        public string Name { get; }

        /// <summary>Whether it can be fought again once the level has been left.</summary>
        public bool IsRepeated { get; }
    }
}
