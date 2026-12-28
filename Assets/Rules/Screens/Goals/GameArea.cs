using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>One of the areas of the game, to which quests belong.</summary>
    internal sealed class GameArea
    {
        // The number of the story that says where the party is.
        private const string CURRENT = "current_planet";

        // What the record of a quest says its area with.
        private const string AREA = "area";

        // In the order of the game's list. The names are those in the records.
        private static readonly IReadOnlyList<GameArea> ALL = new[]
        {
            new GameArea("Anachronox", "anox", 1),
            new GameArea("Sender Station", "ss", 2),
            new GameArea("Sunder", "sunder", 3),
            new GameArea("Democratus", "demo", 4),
            new GameArea("Verilent Hive", "hive", 5),
            new GameArea("Hephaestus", "heph", 6),
            new GameArea("Krapton", "krapton", 7),
            new GameArea("Whitendon", "whit", 8),
            new GameArea("Commiteon", "comm", 20),
            new GameArea("Doren", "doren", 21),
            new GameArea("Tensil", "tensil", 22),
            new GameArea("Ballotine", "ballotine", 23),
            new GameArea("Limbus", "limbus", 9),
        };

        private readonly int number;

        private GameArea(string name, string word, int number)
        {
            Name = name;
            Word = word;
            this.number = number;
        }

        public string Name { get; }

        /// <summary>What the name of the file about it ends with.</summary>
        public string Word { get; }

        /// <summary>The one that the party is in; null when that is not known.</summary>
        public static GameArea CurrentOf(Story story)
        {
            double current = Math.Truncate(story.Variables.Number(CURRENT));
            return ALL.FirstOrDefault(area => area.number == current);
        }

        /// <summary>
        /// Those that the player has to do with, in their order: the party is there, or was given a quest that belongs
        /// there, whatever has become of it.
        /// </summary>
        public static IReadOnlyList<GameArea> InUse(Story story, IGameRecords records)
        {
            var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Quest quest in story.Quests.All)
            {
                GameRecord record = records.Find(quest.Name);
                if (record != null)
                {
                    named.Add(record.Text(AREA));
                }
            }

            GameArea current = CurrentOf(story);
            return ALL.Where(area => area == current || named.Contains(area.Name)).ToArray();
        }
    }
}
