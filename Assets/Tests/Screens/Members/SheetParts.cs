using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A text says its own name, and its values after it.</summary>
    internal sealed class SheetTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values.Length == 0 ? name : $"{name}[{string.Join("|", values)}]";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>
    /// The records, and what goes by them. A thing's slot and its effects are what the test says, a device has the
    /// power and the affinity that its record has.
    /// </summary>
    internal sealed class SheetThings : IGameRecords, IThings, IDevices, ISpells
    {
        private const int NODES = 7;

        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<Device, GameRecord> devices = new Dictionary<Device, GameRecord>();

        public IReadOnlyCollection<GameRecord> All => records.Values;

        /// <summary>Makes a record. The slot is one of its values, or not there.</summary>
        public void Add(string name, params (string Key, string Value)[] values) =>
            records[name] = new GameRecord(
                name, default, values.ToDictionary(one => one.Key, one => one.Value, StringComparer.OrdinalIgnoreCase));

        public GameRecord Find(string name) => name != null && records.TryGetValue(name, out var found) ? found : null;

        public Slot? SlotOf(GameRecord thing) =>
            thing != null && Enum.TryParse(thing.Text("slot"), out Slot slot) ? slot : (Slot?)null;

        /// <summary>An effect "all" for each thing, as strong as its record says.</summary>
        public IReadOnlyList<Effect> EffectsOf(Member member) =>
            member.Worn.Select(one => Find(one.Name)).Where(one => one.Has("all"))
                .Select(one => new Effect("all", one.Whole("all"))).ToArray();

        public Device Look(Thing thing)
        {
            GameRecord record = Find(thing?.Name);
            if (SlotOf(record) != Slot.Mystech)
            {
                return null;
            }

            var device = new Device(
                new Bug?[NODES], Enumerable.Repeat(default(DeviceSlot), Device.ROWS * Device.COLUMNS), default);
            devices[device] = record;
            return device;
        }

        public DeviceBars Bars(Device device) =>
            device == null ? default : new DeviceBars(devices[device].Whole("power"), devices[device].Whole("harmony"));

        /// <summary>That of the record, and ten times the level of who uses it.</summary>
        public float Affinity(Device device, Member user) =>
            device == null ? 0f : devices[device].Whole("affinity") + 10f * user.Level;

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) => throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();

        public bool IsFixed(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Thing> ForBench(Party party) => throw new NotSupportedException();

        public Thing HolderOf(Party party, BoxedBug bug) => throw new NotSupportedException();

        public Seating CanPut(Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        public Seating Put(Story story, Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        public void TakeOut(Story story, Thing device, Seat seat) => throw new NotSupportedException();

        public bool Free(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Empty(Story story, Thing device) => throw new NotSupportedException();

        public void SetOpen(Story story, Thing device, int row, int column, bool isOpen) =>
            throw new NotSupportedException();

        public void AddInsides(Story story) => throw new NotSupportedException();

        public Spell Look(Device device, int row, int times) => throw new NotSupportedException();

        public IReadOnlyList<SpellRow> Rows(Device device, Member user) => throw new NotSupportedException();

        public IReadOnlyList<SpellPower> Powers(Device device, int row, Member user) =>
            throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOn(Spell spell, GameRecord target, bool isFriend, float factor) =>
            throw new NotSupportedException();

        public float? Worth(Device device, Member user) => throw new NotSupportedException();
    }

    /// <summary>
    /// A level n takes n times n hundreds of experience. Each figure for battles has its own number, to which the
    /// effects come, and the bonus of the body or that of the mind.
    /// </summary>
    internal sealed class SheetMembers : IMembers
    {
        public int ExperienceAt(float level) => (int)(level * level * 100f);

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects)
        {
            int more = (int)effects.Sum(one => one.Amount);
            int body = (int)attributes.Might + bodyBonus + more, mind = (int)attributes.Wisdom + mindBonus + more;
            return new BattleFigures(body + 1, body + 2, mind + 3, mind + 4, body + 5, body + 6);
        }

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Join(Party party, string name) => throw new NotSupportedException();

        public void Leave(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void Gain(Member member, int experience) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();
    }
}
