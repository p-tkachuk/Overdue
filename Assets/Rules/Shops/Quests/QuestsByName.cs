using System;
using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>
    /// The quests that the party was given, to find many of them quickly. Finds the same ones as
    /// <see cref="Quests.Find"/>, as long as nobody else changes them.
    /// </summary>
    internal sealed class QuestsByName
    {
        private readonly Dictionary<string, Quest> quests =
            new Dictionary<string, Quest>(StringComparer.OrdinalIgnoreCase);

        private readonly Quests given;

        public QuestsByName(Quests given)
        {
            this.given = given;
            foreach (Quest quest in given.All)
            {
                Know(quest);
            }
        }

        /// <summary>Null for one that was not given, and without a name.</summary>
        public Quest Find(string name) =>
            !string.IsNullOrEmpty(name) && quests.TryGetValue(name, out Quest found) ? found : null;

        /// <summary>Gives the party another quest, behind the others.</summary>
        public void Add(Quest quest)
        {
            given.All.Add(quest);
            Know(quest);
        }

        // Of two with one name the first one counts.
        private void Know(Quest quest)
        {
            if (quest.Name != null)
            {
                quests.TryAdd(quest.Name, quest);
            }
        }
    }
}
