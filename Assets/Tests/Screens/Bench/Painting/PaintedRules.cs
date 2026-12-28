using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Made-up rules of bugs, devices and things. A bug can be put wherever <see cref="Refused"/> does not say
    /// otherwise. A kind has the name "Kind3", the code "code3" and the output 13; the output on a node is the kind's
    /// and ten times the node's number.
    /// </summary>
    internal sealed class PaintedRules : IDevices, IBugs, ISpells, IThings
    {
        private const int SLOTS = Device.ROWS * Device.COLUMNS;

        private readonly Dictionary<Thing, Inside> insides = new Dictionary<Thing, Inside>();

        public IReadOnlyList<BugKind> Kinds { get; } = Enumerable.Range(0, Bug.KINDS)
            .Select(kind => new BugKind("Kind" + kind, "code" + kind, null, 10 + kind)).ToArray();

        /// <summary>What <see cref="CanPut"/> says of a seat.</summary>
        public Dictionary<Seat, Seating> Refused { get; } = new Dictionary<Seat, Seating>();

        /// <summary>The nodes that have lines between them, in this order.</summary>
        public BugLine[] LinesOfAll { get; set; } = Array.Empty<BugLine>();

        /// <param name="open">The open slots.</param>
        public Thing Make(string name, params Seat[] open)
        {
            var device = new Thing(name);
            insides[device] = new Inside { Open = open };
            return device;
        }

        public void Put(Thing device, Seat seat, BoxedBug bug)
        {
            insides[device].Bugs[seat] = bug;
            bug.Device = insides.Keys.ToList().IndexOf(device) + 1;
        }

        /// <summary>What a slot costs and puts out.</summary>
        public void SetFigures(Thing device, Seat slot, int cost, int output) =>
            insides[device].Figures[slot] = (cost, output);

        public void SetState(Thing device, DeviceState state) => insides[device].State = state;

        public Device Look(Thing thing)
        {
            Inside inside = insides[thing];
            return new Device(
                Enumerable.Range(0, Bug.NODES).Select(node => inside.At(Seat.OnNode(node))),
                Enumerable.Range(0, SLOTS).Select(slot => Seat.InSlot(slot / Device.COLUMNS, slot % Device.COLUMNS))
                    .Select(seat => inside.SlotAt(seat)),
                inside.State);
        }

        public Thing HolderOf(Party party, BoxedBug bug) => insides
            .Where(one => one.Value.Bugs.ContainsValue(bug)).Select(one => one.Key).FirstOrDefault();

        public Seating CanPut(Thing device, Seat seat, BoxedBug bug) =>
            Refused.TryGetValue(seat, out Seating why) ? why : Seating.Done;

        public float Multiplier(Bug bug, int node) => 1f + node * 0.25f;

        public int Output(Bug bug, int node) => Kinds[bug.Kind].Output + 10 * node;

        public IReadOnlyList<BugLine> Lines(Bug bug) => LinesOfAll;

        public DeviceBars Bars(Device device) => new DeviceBars(62.5f, 31f);

        public string ShownName(Thing thing) => "The " + thing.Name;

        bool IDevices.IsFixed(Thing thing) => throw new NotSupportedException();

        IReadOnlyList<Thing> IDevices.ForBench(Party party) => throw new NotSupportedException();

        Seating IDevices.Put(Story story, Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        void IDevices.TakeOut(Story story, Thing device, Seat seat) => throw new NotSupportedException();

        bool IDevices.Free(Story story, BoxedBug bug) => throw new NotSupportedException();

        void IDevices.Empty(Story story, Thing device) => throw new NotSupportedException();

        void IDevices.SetOpen(Story story, Thing device, int row, int column, bool isOpen) =>
            throw new NotSupportedException();

        void IDevices.AddInsides(Story story) => throw new NotSupportedException();

        int? IBugs.KindOf(string name) => throw new NotSupportedException();

        bool IBugs.Catch(Story story, int kind, int count, float spread) => throw new NotSupportedException();

        void IBugs.AddPetal(Story story) => throw new NotSupportedException();

        Feeding IBugs.Feed(Story story, BoxedBug bug) => throw new NotSupportedException();

        void IBugs.Release(Story story, BoxedBug bug) => throw new NotSupportedException();

        BoxedBug IBugs.Add(Story story, Bug bug) => throw new NotSupportedException();

        bool IBugs.Change(Story story, BoxedBug bug, Nodes nodes) => throw new NotSupportedException();

        void IBugs.Read(byte[] block, BugBox box) => throw new NotSupportedException();

        byte[] IBugs.Write(BugBox box) => throw new NotSupportedException();

        Spell ISpells.Look(Device device, int row, int times) => throw new NotSupportedException();

        IReadOnlyList<SpellRow> ISpells.Rows(Device device, Member user) => throw new NotSupportedException();

        IReadOnlyList<SpellPower> ISpells.Powers(Device device, int row, Member user) =>
            throw new NotSupportedException();

        IReadOnlyList<Effect> ISpells.EffectsOn(Spell spell, GameRecord target, bool isFriend, float factor) =>
            throw new NotSupportedException();

        float ISpells.Affinity(Device device, Member user) => throw new NotSupportedException();

        float? ISpells.Worth(Device device, Member user) => throw new NotSupportedException();

        bool IThings.Give(Party party, string name, int count) => throw new NotSupportedException();

        int IThings.Take(Party party, string name, int count) => throw new NotSupportedException();

        void IThings.Sort(Party party) => throw new NotSupportedException();

        IReadOnlyList<Effect> IThings.Effects(string text) => throw new NotSupportedException();

        IReadOnlyList<Effect> IThings.EffectsOf(Member member) => throw new NotSupportedException();

        Slot? IThings.SlotOf(GameRecord thing) => throw new NotSupportedException();

        bool IThings.CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        bool IThings.PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        void IThings.TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        Member IThings.With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        void IThings.WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        Liking IThings.Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        Usability IThings.CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        bool IThings.Use(Party party, Member member, string name, out string entry) =>
            throw new NotSupportedException();

        bool IThings.Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        void IThings.AddNrg(Member member, float amount) => throw new NotSupportedException();

        void IThings.SetShields(Member member, int shields) => throw new NotSupportedException();

        private sealed class Inside
        {
            public Seat[] Open { get; set; }

            public Dictionary<Seat, BoxedBug> Bugs { get; } = new Dictionary<Seat, BoxedBug>();

            /// <summary>Of the slots that do not cost 21 and put out 34.</summary>
            public Dictionary<Seat, (int Cost, int Output)> Figures { get; } =
                new Dictionary<Seat, (int Cost, int Output)>();

            public DeviceState State { get; set; }

            public DeviceSlot SlotAt(Seat seat)
            {
                (int cost, int output) = Figures.TryGetValue(seat, out (int, int) own) ? own : (21, 34);
                return new DeviceSlot(Open.Contains(seat), At(seat), cost, output);
            }

            public Bug? At(Seat seat) => Bugs.TryGetValue(seat, out BoxedBug bug) ? bug.Bug : (Bug?)null;
        }
    }
}
