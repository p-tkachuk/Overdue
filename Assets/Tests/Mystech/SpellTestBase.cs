using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The piece on the made-up data, and devices as the tests need them. What a slot costs and puts out is written
    /// down with it, and need not fit the bugs on the nodes: the piece takes it as it is.
    /// </summary>
    public abstract class SpellTestBase
    {
        private protected const Nodes WHITE = Nodes.White;
        private protected const Nodes RED = Nodes.Red;
        private protected const Nodes YELLOW = Nodes.Yellow;

        private readonly Dictionary<int, Bug> onNodes = new Dictionary<int, Bug>();
        private readonly Dictionary<(int, int), DeviceSlot> inSlots = new Dictionary<(int, int), DeviceSlot>();

        private protected SpellShelf Data { get; private set; }

        private protected SpellBugs Bugs { get; private set; }

        private protected ISpells Spells { get; private set; }

        /// <summary>What the calls below have put together so far.</summary>
        private protected Device Device => new Device(
            Enumerable.Range(0, Bug.NODES).Select(node => onNodes.TryGetValue(node, out Bug bug) ? bug : (Bug?)null),
            Enumerable.Range(0, Device.ROWS * Device.COLUMNS).Select(
                at => inSlots.TryGetValue((at / Device.COLUMNS, at % Device.COLUMNS), out DeviceSlot slot)
                    ? slot : new DeviceSlot(true, null, 0, 0)),
            DeviceState.Ready);

        [SetUp]
        public void Make()
        {
            onNodes.Clear();
            inSlots.Clear();
            Use(new SpellShelf(), new SpellBugs());
        }

        private protected void Use(SpellShelf data, SpellBugs bugs)
        {
            Data = data;
            Bugs = bugs;
            Spells = SpellsUnderTest.Make(data, bugs, new Dice(1));
        }

        private protected void Slot(int row, int column, int kind, int cost, int output, Nodes nodes = WHITE) =>
            inSlots[(row, column)] = new DeviceSlot(true, new Bug(kind, nodes), cost, output);

        private protected void Node(int node, int kind, Nodes nodes = WHITE) => onNodes[node] = new Bug(kind, nodes);

        private protected void WildOnEveryNode() => Enumerable.Range(0, Bug.NODES).ToList()
            .ForEach(node => Node(node, Bug.WILD, (Nodes)(node * 2)));

        /// <summary>Begins another device.</summary>
        private protected void Anew()
        {
            onNodes.Clear();
            inSlots.Clear();
        }

        private protected Spell Look(int times = 1, int row = 0) => Spells.Look(Device, row, times);

        /// <summary>Somebody with more NRG than any row takes.</summary>
        private protected static Member Somebody(
            string name = SpellShelf.IVORY, float nrg = 9000f, float most = 9000f, int atOnce = 9000) =>
            new Member(name) { Nrg = nrg, MostNrg = most, NrgAtOnce = atOnce };

        /// <summary>The effects as a text of a thing has them.</summary>
        private protected static string Text(IEnumerable<Effect> effects) =>
            string.Join(";", effects.Select(one => $"{one.Name}={one.Amount}"));
    }
}
