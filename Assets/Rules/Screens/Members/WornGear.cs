using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>Finds what a member wears in a slot.</summary>
    internal sealed class WornGear
    {
        private readonly IGameRecords records;
        private readonly IThings things;

        public WornGear(IGameRecords records, IThings things)
        {
            this.records = records;
            this.things = things;
        }

        public bool Has(Member member, Slot slot) => TryFind(member, slot, out _, out _);

        /// <summary>The first thing that is worn there.</summary>
        public bool TryFind(Member member, Slot slot, out Thing thing, out GameRecord record)
        {
            for (int at = 0; at < member.Worn.Count; at++)
            {
                thing = member.Worn[at];
                record = records.Find(thing.Name);
                if (record != null && things.SlotOf(record) == slot)
                {
                    return true;
                }
            }

            thing = null;
            record = null;
            return false;
        }
    }
}
