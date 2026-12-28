using System.Linq;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Knows which spell of the device that somebody wears is meant by his turn.</summary>
    internal sealed class WornSpells
    {
        private readonly ISpells spells;
        private readonly IDevices devices;
        private readonly IThings things;
        private readonly IGameRecords records;

        public WornSpells(ISpells spells, IDevices devices, IThings things, IGameRecords records)
        {
            this.spells = spells;
            this.devices = devices;
            this.things = things;
            this.records = records;
        }

        /// <returns>Null when he wears no device, or when it has no such spell.</returns>
        public Spell Find(Turn turn)
        {
            Thing worn = turn.Who.Member.Worn.FirstOrDefault(IsDevice);
            Device device = worn == null ? null : devices.Look(worn);
            return device == null ? null : spells.Look(device, turn.Row, turn.Times);
        }

        private bool IsDevice(Thing thing)
        {
            GameRecord record = records.Find(thing.Name);
            return record != null && things.SlotOf(record) == Slot.Mystech;
        }
    }
}
