using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A new story and the rules, with <see cref="MadeUpBugs"/>.</summary>
    public abstract class MystechTestBase
    {
        private protected const Nodes RED = Nodes.White | Nodes.Red;
        private protected const Nodes GREEN = Nodes.White | Nodes.Green;

        private protected MadeUpBugs Data { get; private set; }

        private protected IBugs Bugs { get; private set; }

        private protected IDevices Devices { get; private set; }

        private protected Story Story { get; set; }

        [SetUp]
        public void Make() => Use(new MadeUpBugs());

        private protected void Use(MadeUpBugs data, int seed = 1)
        {
            Data = data;
            var made = new MystechUnderTest(data, new Dice(seed));
            Bugs = made.Bugs;
            Devices = made.Devices;
            Story = new Story();
        }

        /// <summary>The story gets a bug.</summary>
        private protected BoxedBug Have(int kind, Nodes nodes)
        {
            BoxedBug bug = Bugs.Add(Story, new Bug(kind, nodes));
            Assert.That(bug, Is.Not.Null);
            return bug;
        }

        /// <summary>A new device that the party carries.</summary>
        private protected Thing Carry(string name)
        {
            var thing = new Thing(name);
            Story.Party.Things.Add(thing);
            return thing;
        }

        /// <summary>A new device that somebody wears.</summary>
        private protected Thing Wear(string name, Member member)
        {
            var thing = new Thing(name);
            member.Worn.Add(thing);
            return thing;
        }

        private protected void PutInSlot(Thing device, int row, int column, BoxedBug bug) =>
            Assert.That(Devices.Put(Story, device, Seat.InSlot(row, column), bug), Is.EqualTo(Seating.Done));

        private protected void PutOnNode(Thing device, int node, BoxedBug bug) =>
            Assert.That(Devices.Put(Story, device, Seat.OnNode(node), bug), Is.EqualTo(Seating.Done));

        private protected Bug? InSlot(Thing device, int row, int column) => Devices.Look(device).Slot(row, column).Bug;

        private protected Bug? OnNode(Thing device, int node) => Devices.Look(device).OnNode(node);

        private protected IEnumerable<Nodes> NodesOf(int kind) => Story.Bugs.Of(kind).Select(one => one.Bug.Nodes);

        private protected int BugsInTheBox() => Enumerable.Range(0, Bug.KINDS).Sum(kind => Story.Bugs.Of(kind).Count);

        private protected static void AreFree(params BoxedBug[] bugs) =>
            Assert.That(bugs.Select(one => one.Device), Is.All.EqualTo(0));
    }
}
