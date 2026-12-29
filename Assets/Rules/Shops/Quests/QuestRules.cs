using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>Gives quests, marks them as done and takes them away.</summary>
    internal sealed class QuestRules : IQuests
    {
        private readonly IGameRecords records;
        private readonly IMembers members;
        private readonly GoalList goals;
        private readonly WorthRules worths;
        private readonly Choices choices;

        public QuestRules(IGameRecords records, IMembers members, Choices choices)
        {
            this.records = records;
            this.members = members;
            this.choices = choices;
            goals = new GoalList(records);
            worths = new WorthRules(records, members);
        }

        public void Give(Quests quests, string name)
        {
            if (quests != null && !string.IsNullOrEmpty(name))
            {
                var given = new QuestsByName(quests);
                Walk.Down(name, one => GiveOne(quests, given, one));
            }
        }

        public void Complete(Story story, string name)
        {
            if (story == null)
            {
                return;
            }

            var given = new QuestsByName(story.Quests);
            Walk.Down(name, one => CompleteOne(story, given.Find(one)));
        }

        public void Cancel(Quests quests, string name)
        {
            Quest quest = string.IsNullOrEmpty(name) ? null : quests?.Find(name);
            if (quest != null)
            {
                quests.All.Remove(quest);
            }
        }

        public IReadOnlyList<Goal> Goals(Quests quests, string area = null) =>
            quests == null ? Array.Empty<Goal>() : goals.Of(quests, area);

        public bool SetWorth(LevelWorth worth, string name)
        {
            GameRecord level = string.IsNullOrEmpty(name) ? null : records.Find(name);
            if (worth == null || level == null || level.Kind != RecordKind.Level)
            {
                return false;
            }

            worths.Set(worth, level);
            return true;
        }

        // Returns the names of the quests that are to be given next.
        private IEnumerable<string> GiveOne(Quests quests, QuestsByName given, string name)
        {
            if (given.Find(name) != null)
            {
                return Array.Empty<string>();
            }

            // Asked for before the quest is there, so that it never becomes a part of itself.
            GameRecord record = records.Find(name);
            Quest parent = record != null && record.Says(RecordWords.PARENT)
                ? given.Find(record.Text(RecordWords.PARENT))
                : null;
            var quest = new Quest(record?.Name ?? name);
            if (choices.MendsGoals)
            {
                TakeParts(quest, quests);
            }

            given.Add(quest);
            if (parent != null && !parent.Parts.Contains(quest.Name, StringComparer.OrdinalIgnoreCase))
            {
                parent.Parts.Add(quest.Name);
            }

            return record == null
                ? Array.Empty<string>()
                : record.Text(RecordWords.GIVEN_WITH).Split(RecordWords.BETWEEN)
                    .Select(one => one.Trim()).Where(one => one.Length > 0);
        }

        // In the game a quest that was given before the one that it belongs to never becomes its part, and is not seen.
        private void TakeParts(Quest quest, Quests quests)
        {
            foreach (Quest one in quests.All)
            {
                string parent = records.Find(one.Name)?.Text(RecordWords.PARENT);
                if (string.Equals(parent, quest.Name, StringComparison.OrdinalIgnoreCase))
                {
                    quest.Parts.Add(one.Name);
                }
            }
        }

        // Returns the names of the quests that are to be done next.
        private IEnumerable<string> CompleteOne(Story story, Quest quest)
        {
            if (quest == null || quest.IsDone)
            {
                return Array.Empty<string>();
            }

            quest.IsDone = true;
            float shares = records.Find(quest.Name)?.Number(RecordWords.SHARES) ?? 0;

            // As a float again before it is cut: three times a third of 100 is 100, and not a little less.
            int experience = Numbers.Cut((float)(shares * story.Worth.PerQuestShare));
            foreach (Member member in story.Party.Members)
            {
                members.Gain(member, experience);
            }

            return quest.Parts;
        }
    }
}
