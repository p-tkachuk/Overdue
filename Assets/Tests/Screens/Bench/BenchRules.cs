using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Made-up rules of bugs and devices. A bug on a node that no bug in a slot covers any more falls out, as with the
    /// real ones. The box is in the order of the numbers of the nodes. A change makes a new <see cref="Device"/>; one
    /// that was asked for before stays as it was.
    /// </summary>
    internal sealed class BenchRules : IDevices, IBugs
    {
        private static readonly string[] NAMES = { "Ant", "Bee", "Cicada", "Drone", "Earwig", "Fly", "Gnat", "Hornet" };
        private static readonly int?[] OPPOSITES = { 3, 4, 5, 0, 1, 2, 7, 6 };

        private readonly Dictionary<Thing, BoxedBug[]> insides = new Dictionary<Thing, BoxedBug[]>();
        private readonly Dictionary<Thing, int[]> rows = new Dictionary<Thing, int[]>();

        /// <summary>The devices for the bench.</summary>
        public List<Thing> Devices { get; } = new List<Thing>();

        public IReadOnlyList<BugKind> Kinds { get; } = Enumerable.Range(0, Bug.KINDS).Select(kind => new BugKind(
            kind == Bug.WILD ? "Wild" : kind < NAMES.Length ? NAMES[kind] : "None" + kind, "code " + kind,
            kind < OPPOSITES.Length ? OPPOSITES[kind] : null, 10)).ToArray();

        /// <summary>Whether any bug that eats would be like another one.</summary>
        public bool IsLikeAnother { get; set; }

        /// <param name="open">How many slots are open in each row.</param>
        public void Make(Thing device, int[] open)
        {
            Devices.Add(device);
            rows[device] = open.Concat(new int[Device.ROWS - open.Length]).ToArray();
            insides[device] = new BoxedBug[Bug.NODES + Device.ROWS * Device.COLUMNS];
        }

        /// <summary>Puts a bug on a seat, whatever the rules say.</summary>
        public void Seat(Thing device, Seat seat, BoxedBug bug) => insides[device][PlaceOf(seat)] = bug;

        /// <summary>The bug on a seat; null for none.</summary>
        public BoxedBug On(Thing device, Seat seat) => insides[device][PlaceOf(seat)];

        public IReadOnlyList<Thing> ForBench(Party party) => Devices.ToArray();

        public Device Look(Thing thing) => new Device(
            insides[thing].Take(Bug.NODES).Select(one => one?.Bug),
            Enumerable.Range(0, Device.ROWS * Device.COLUMNS).Select(slot => new DeviceSlot(
                IsOpen(thing, slot / Device.COLUMNS, slot % Device.COLUMNS), insides[thing][Bug.NODES + slot]?.Bug,
                0, 0)),
            DeviceState.Ready);

        public Seating CanPut(Thing device, Seat seat, BoxedBug bug)
        {
            if (!seat.IsNode)
            {
                return IsOpen(device, seat.Row, seat.Column) ? Seating.Done : Seating.Closed;
            }

            BoxedBug[] inside = insides[device];
            return !IsCovered(inside, seat.Node, bug) ? Seating.NotCovered
                : inside.Take(Bug.NODES).Where((one, node) => node != seat.Node && one != null && one != bug)
                    .Any(one => one.Bug.Kind == Kinds[bug.Bug.Kind].Opposite) ? Seating.Opposed
                : Seating.Done;
        }

        public Seating Put(Story story, Thing device, Seat seat, BoxedBug bug)
        {
            Seating answer = CanPut(device, seat, bug);
            if (answer == Seating.Done)
            {
                Free(story, bug);
                insides[device][PlaceOf(seat)] = bug;
                DropUncovered();
            }

            return answer;
        }

        public bool Free(Story story, BoxedBug bug)
        {
            foreach (BoxedBug[] inside in insides.Values)
            {
                int place = Array.IndexOf(inside, bug);
                if (place >= 0)
                {
                    inside[place] = null;
                    DropUncovered();
                    return true;
                }
            }

            return false;
        }

        public void Empty(Story story, Thing device) => Array.Clear(insides[device], 0, insides[device].Length);

        public Feeding Feed(Story story, BoxedBug bug)
        {
            if (bug.Bug.Size == Bug.NODES || story.Bugs.Petals < 1 || IsLikeAnother)
            {
                return bug.Bug.Size == Bug.NODES ? Feeding.Full : IsLikeAnother ? Feeding.LikeAnother : Feeding.NoPetal;
            }

            Free(story, bug);
            Nodes missing = Nodes.All & ~bug.Bug.Nodes;
            bug.Bug = new Bug(bug.Bug.Kind, bug.Bug.Nodes | (missing & (Nodes)(-(int)missing)));
            story.Bugs.Petals--;
            Sort(story.Bugs.Of(bug.Bug.Kind));
            return Feeding.Fed;
        }

        public void Release(Story story, BoxedBug bug)
        {
            Free(story, bug);
            story.Bugs.Of(bug.Bug.Kind).Remove(bug);
        }

        public static void Sort(IList<BoxedBug> row)
        {
            BoxedBug[] sorted = row.OrderBy(one => (int)one.Bug.Nodes).ToArray();
            row.Clear();
            foreach (BoxedBug bug in sorted)
            {
                row.Add(bug);
            }
        }

        public bool IsFixed(Thing thing) => throw new NotSupportedException();

        public Thing HolderOf(Party party, BoxedBug bug) =>
            insides.Where(one => one.Value.Contains(bug)).Select(one => one.Key).FirstOrDefault();

        public void TakeOut(Story story, Thing device, Seat seat)
        {
            insides[device][PlaceOf(seat)] = null;
            DropUncovered();
        }

        public void SetOpen(Story story, Thing device, int row, int column, bool isOpen) =>
            throw new NotSupportedException();

        public void AddInsides(Story story) => throw new NotSupportedException();

        public int? KindOf(string name) => throw new NotSupportedException();

        public float Multiplier(Bug bug, int node) => throw new NotSupportedException();

        public int Output(Bug bug, int node) => throw new NotSupportedException();

        public IReadOnlyList<BugLine> Lines(Bug bug) => throw new NotSupportedException();

        public bool Catch(Story story, int kind, int count, float spread) => throw new NotSupportedException();

        public void AddPetal(Story story) => throw new NotSupportedException();

        public BoxedBug Add(Story story, Bug bug) => throw new NotSupportedException();

        public bool Change(Story story, BoxedBug bug, Nodes nodes) => throw new NotSupportedException();

        public void Read(byte[] block, BugBox box) => throw new NotSupportedException();

        public byte[] Write(BugBox box) => throw new NotSupportedException();

        private static int PlaceOf(Seat seat) =>
            seat.IsNode ? seat.Node : Bug.NODES + seat.Row * Device.COLUMNS + seat.Column;

        private static bool IsCovered(BoxedBug[] inside, int node, BoxedBug without) =>
            inside.Skip(Bug.NODES).Any(one => one != null && one != without && one.Bug.Covers(node));

        private bool IsOpen(Thing device, int row, int column) => column < rows[device][row];

        private void DropUncovered()
        {
            foreach (BoxedBug[] inside in insides.Values)
            {
                for (int node = 0; node < Bug.NODES; node++)
                {
                    inside[node] = IsCovered(inside, node, null) ? inside[node] : null;
                }
            }
        }
    }
}
