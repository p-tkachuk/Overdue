using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Basics;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>Works out what experience is worth from the record of a level.</summary>
    internal sealed class WorthRules
    {
        // For a level that has no monsters, or no quests.
        private const double SHARES_OF_NOTHING = 10;

        private const double SHARES_OF_A_MONSTER = 1;
        private const double ALL_FOR_BATTLES = 1;
        private const int FIRST_LINE = 1;

        private readonly IGameRecords records;
        private readonly IMembers members;

        public WorthRules(IGameRecords records, IMembers members)
        {
            this.records = records;
            this.members = members;
        }

        public void Set(LevelWorth worth, GameRecord level)
        {
            worth.Name = level.Name;
            worth.Master = level.Number(RecordWords.MASTER_LEVEL);
            worth.Levels = level.Number(RecordWords.LEVELS);

            // In doubles up to the end: as a float, .6 of something leaves a little less than .4 for the quests.
            double experience =
                (double)members.ExperienceAt(worth.Master + worth.Levels) - members.ExperienceAt(worth.Master);
            double battles = NumberOf(level, RecordWords.BATTLES_PART, ALL_FOR_BATTLES);
            double monsters = SumOf(Lines(level, RecordWords.MONSTER).Select(SharesOfMonsters));
            double quests = SumOf(Lines(level, RecordWords.QUEST).Select(
                name => NumberOf(records.Find(name.Trim()), RecordWords.SHARES, 0)));

            worth.Experience = (float)experience;
            worth.BattlesPart = (float)battles;
            worth.MonsterShares = (float)monsters;
            worth.PerMonsterShare = (float)(experience * battles / monsters);
            worth.QuestShares = (float)quests;
            worth.PerQuestShare = (float)(experience * (1 - battles) / quests);
        }

        private static double SumOf(IEnumerable<double> shares)
        {
            double sum = shares.Sum();
            return sum == 0 ? SHARES_OF_NOTHING : sum;
        }

        // The values of a list, whose keys are numbered up to the first one that is missing.
        private static IEnumerable<string> Lines(GameRecord level, string key)
        {
            for (int number = FIRST_LINE; ; number++)
            {
                string numbered = key + number.ToString(CultureInfo.InvariantCulture);
                if (!level.Has(numbered))
                {
                    yield break;
                }

                yield return level.Text(numbered);
            }
        }

        // A line has a monster's name and how many there are of it. Without a number it is one.
        private double SharesOfMonsters(string line)
        {
            int end = line.IndexOf(RecordWords.BETWEEN);
            string name = end < 0 ? line : line.Substring(0, end);
            string count = end < 0 ? string.Empty : line.Substring(end + 1);
            return (string.IsNullOrWhiteSpace(count) ? 1 : LeadingNumber.Of(count))
                * NumberOf(records.Find(name.Trim()), RecordWords.SHARES, SHARES_OF_A_MONSTER);
        }

        private static double NumberOf(GameRecord record, string key, double otherwise) =>
            record != null && record.Says(key) ? LeadingNumber.Of(record.Text(key)) : otherwise;
    }
}
