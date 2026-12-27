using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for what the beaten leave: money and a thing by the words "money" and "thing" of the record.
    /// </summary>
    internal sealed class StageDrops : IDrops
    {
        /// <summary>The difficulty that each drawing was asked with.</summary>
        public List<double> Difficulties { get; } = new List<double>();

        /// <summary>What the party was given, such as "30 Cup x2".</summary>
        public List<string> Given { get; } = new List<string>();

        public Drop Draw(GameRecord record, double difficulty)
        {
            Difficulties.Add(difficulty);
            return new Drop(record.Whole("money"), record.Has("thing")
                ? new[] { new DroppedThings(record.Text("thing"), 2) }
                : null);
        }

        public void Give(Party party, Drop drop)
        {
            party.Money += drop.Money;
            Given.Add($"{drop.Money} " + string.Join(",", drop.Things.Select(one => $"{one.Name} x{one.Count}")));
        }
    }
}
