using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>
    /// Makes the list of goals from the quests that are not done, and from done parts that have some of these below.
    /// </summary>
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
            var done = new List<(Goal Goal, List<Goal> Among)>();
            Walk.Down((Quest: top, Among: goals), one =>
            {
                GameRecord record = one.Quest == null ? null : records.Find(one.Quest.Name);
                if (record == null || !listed.Add(one.Quest))
                {
                    return Array.Empty<(Quest, List<Goal>)>();
                }

                var parts = new List<Goal>();
                string text = one.Quest.IsDone ? null : record.Text(RecordWords.DESCRIPTION);
                var goal = new Goal(one.Quest.Name, text, parts);
                one.Among.Add(goal);
                if (one.Quest.IsDone)
                {
                    done.Add((goal, one.Among));
                }

                return one.Quest.Parts.Select(name => (given.Find(name), parts));
            });

            RemoveFinished(done);
        }

        // Takes away the done ones below which nothing is to do. Each came before those below it, so from the last to
        // the first it is known of all below one whether they stay.
        private static void RemoveFinished(List<(Goal Goal, List<Goal> Among)> done)
        {
            for (int index = done.Count - 1; index >= 0; index--)
            {
                (Goal goal, List<Goal> among) = done[index];
                if (goal.Parts.Count == 0)
                {
                    among.Remove(goal);
                }
            }
        }
    }
}
