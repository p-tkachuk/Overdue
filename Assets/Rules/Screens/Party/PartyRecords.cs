using System;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What the page has to know of a thing: its name, its kind, and what its record says.</summary>
    internal sealed class PartyRecords
    {
        private const string DESCRIPTION = "desc", TYPE = "type", ITEM = "item", EFFECT = "effect";

        private readonly IGameRecords records;
        private readonly IThings things;

        public PartyRecords(IGameRecords records, IThings things)
        {
            this.records = records;
            this.things = things;
        }

        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        public GameRecord Of(Thing thing) => records.Find(thing.Name);

        public string NameOf(Thing thing) => things.ShownName(thing);

        /// <summary>Where it is worn; null for what nobody can wear.</summary>
        public Slot? KindOf(Thing thing) => things.SlotOf(Of(thing));

        /// <summary>Null when it has none.</summary>
        public string DescriptionOf(Thing thing)
        {
            GameRecord record = Of(thing);
            return record.Has(DESCRIPTION) ? record.Text(DESCRIPTION) : null;
        }

        /// <summary>Whether it is one of the things for which there are keys with Control.</summary>
        public bool IsItemWithEffect(Thing thing)
        {
            GameRecord record = Of(thing);
            return record.Is(TYPE, ITEM) && record.Has(EFFECT);
        }
    }
}
