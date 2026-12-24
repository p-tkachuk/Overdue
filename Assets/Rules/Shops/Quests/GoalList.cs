using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>Makes the list of goals from the quests that are not done.</summary>
    internal sealed class GoalList
    {
        private readonly IGameRecords records;

        public GoalList(IGameRecords records)
        {
            this.records = records;
        }

        /// <param name="area">Null for all areas.</param>
        public IReadOnlyList<Goal> Of(Quests quests, string area)
        {
            var given = new QuestsByName(quests);
            var general = new List<Goal>();
            var others = new List<Goal>();
            foreach (Quest quest in quests.All)
            {
                GameRecord record = records.Find(quest.Name);
                if (quest.IsDone || record == null || !record.Says(RecordWords.AREA) || record.Says(RecordWords.PARENT))
                {
                    continue;
                }

                if (record.Is(RecordWords.AREA, RecordWords.AREA_GENERAL))
                {
                    AddWithParts(general, quest, given);
                }
                else if (area == null || record.Is(RecordWords.AREA, area))
                {
                    AddWithParts(others, quest, given);
                }
            }

            general.AddRange(others);
            return general;
        }

        // A quest stands only once below a goal. So a list ends in which quests are parts of each other.
        private void AddWithParts(List<Goal> goals, Quest top, QuestsByName given)
        {
            var listed = new HashSet<Quest>();
            Walk.Down((Quest: top, Among: goals), one =>
            {
                GameRecord record = one.Quest == null ? null : records.Find(one.Quest.Name);
                if (record == null || one.Quest.IsDone || !listed.Add(one.Quest))
                {
                    return Array.Empty<(Quest, List<Goal>)>();
                }

                var parts = new List<Goal>();
                one.Among.Add(new Goal(one.Quest.Name, record.Text(RecordWords.DESCRIPTION), parts));
                return one.Quest.Parts.Select(name => (given.Find(name), parts));
            });
        }
    }
}
