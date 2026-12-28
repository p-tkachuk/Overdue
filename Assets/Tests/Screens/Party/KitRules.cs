using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Made-up records and rules of things. A record says its <c>type</c>, how it is <c>shown</c>, whom it is
    /// <c>for</c>, whether it is <c>fixed</c>, when it can be used (<c>use</c> is "now", "later" or missing), which
    /// <c>entry</c> comes out then, and for a device its <c>state</c> and its <c>worth</c>.
    /// </summary>
    internal sealed class KitRules : IGameRecords, IThings, IDevices, ISpells
    {
        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<Device, Thing> holders = new Dictionary<Device, Thing>();

        public IReadOnlyCollection<GameRecord> All => records.Values;

        /// <summary>What was changed, in its order: "sort", "on Rho Hat", "off Rho Hat", "use Rho Pie".</summary>
        public List<string> Done { get; } = new List<string>();

        /// <param name="values">"type=item desc=Round use=now".</param>
        public void Record(string name, string values)
        {
            var all = values.Split(' ').Select(one => one.Split('='))
                .ToDictionary(one => one[0], one => one[1], StringComparer.OrdinalIgnoreCase);
            records[name] = new GameRecord(name, RecordKind.Object, all);
        }

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord record) ? record : null;

        public void Sort(Party party)
        {
            Done.Add("sort");
            Thing[] sorted = party.Things.OrderBy(ShownName, StringComparer.OrdinalIgnoreCase).ToArray();
            party.Things.Clear();
            foreach (Thing thing in sorted)
            {
                party.Things.Add(thing);
            }
        }

        public string ShownName(Thing thing) => thing.Find(OwnValue.GIVEN_NAME)?.Text
            ?? (Find(thing.Name).Has("shown") ? Find(thing.Name).Text("shown") : thing.Name);

        public Slot? SlotOf(GameRecord thing) => thing.Text("type") switch
        {
            "weapon" => Slot.Weapon,
            "mystech" => Slot.Mystech,
            "shield" => Slot.Shield,
            "aux" => Slot.Aux,
            _ => null,
        };

        public bool CanWear(Member member, GameRecord thing) => SlotOf(thing) != null && IsFor(member, thing);

        public bool PutOn(Party party, Member member, Thing carried)
        {
            Slot? slot = SlotOf(Find(carried.Name));
            Thing[] there = member.Worn.Where(one => SlotOf(Find(one.Name)) == slot).ToArray();
            if (there.Length >= (slot == Slot.Aux ? 2 : 1))
            {
                member.Worn.Remove(there.Last());
                party.Things.Add(there.Last());
            }

            Done.Add($"on {member.Name} {carried.Name}");
            Drop(party, carried);
            member.Worn.Add(new Thing(carried.Name));
            return true;
        }

        public void TakeOff(Party party, Member member, Thing worn)
        {
            Done.Add($"off {member.Name} {worn.Name}");
            if (member.Worn.Remove(worn))
            {
                party.Things.Add(worn);
            }
        }

        public Member With(Member member, Thing off, Thing on) => new Member(
            member.Name + (off == null ? string.Empty : "-" + off.Name) + (on == null ? string.Empty : "+" + on.Name));

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice)
        {
            IEnumerable<string> worths = party.Things.Where(one => SlotOf(Find(one.Name)) == Slot.Mystech)
                .Select(one => $"{one.Name} {worthOfDevice(one)?.ToString() ?? "none"}");
            Done.Add($"best {member.Name}: {string.Join(", ", worths)}");
        }

        public Usability CanUse(Member member, GameRecord thing) =>
            !thing.Has("use") || !IsFor(member, thing) ? Usability.Never
            : thing.Is("use", "now") ? Usability.Now : Usability.NotNow;

        public bool Use(Party party, Member member, string name, out string entry)
        {
            GameRecord record = Find(name);
            entry = record.Has("entry") ? record.Text("entry") : null;
            Done.Add($"use {member.Name} {name}");
            Drop(party, party.Carried(name));
            return true;
        }

        public void SetShields(Member member, int shields) => Done.Add($"shields {member.Name} {shields}");

        public Device Look(Thing thing)
        {
            if (thing == null || SlotOf(Find(thing.Name)) != Slot.Mystech)
            {
                return null;
            }

            var device = new Device(
                new Bug?[Bug.NODES], new DeviceSlot[Device.ROWS * Device.COLUMNS],
                Find(thing.Name).Has("state") ? DeviceState.SlotIdle : DeviceState.Ready);
            holders[device] = thing;
            return device;
        }

        public bool IsFixed(Thing thing) => Find(thing.Name).Has("fixed");

        public float? Worth(Device device, Member user)
        {
            GameRecord record = Find(holders[device].Name);
            return record.Has("worth") && IsFor(user, record) ? record.Number("worth") : (float?)null;
        }

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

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

        public DeviceBars Bars(Device device) => throw new NotSupportedException();

        public float Affinity(Device device, Member user) => throw new NotSupportedException();

        private static bool IsFor(Member member, GameRecord thing) => !thing.Has("for") || thing.Is("for", member.Name);

        private static void Drop(Party party, Thing carried)
        {
            carried.Count--;
            if (carried.Count == 0)
            {
                party.Things.Remove(carried);
            }
        }
    }
}
