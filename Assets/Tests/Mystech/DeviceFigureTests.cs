using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a slot costs and puts out, and if a device is of any use.</summary>
    public sealed class DeviceFigureTests : MystechTestBase
    {
        private Thing rack;

        [SetUp]
        public void Fill() => rack = Carry(MadeUpBugs.RACK);

        [Test]
        public void ASlotAddsUpTheNodesThatItsBugCovers()
        {
            PutInSlot(rack, 0, 0, Have(MadeUpBugs.MOSS, Nodes.Red | Nodes.Green));
            PutInSlot(rack, 0, 1, Have(MadeUpBugs.MOSS, Nodes.Green));
            PutInSlot(rack, 0, 2, Have(MadeUpBugs.MOSS, Nodes.Cyan));
            // 2 × 8 × 0.25 on white, 1 × 8 × 0.75 on red and 3 × 4 × 1.5 on green.
            PutOnNode(rack, 0, Have(MadeUpBugs.SALT, RED));
            PutOnNode(rack, 1, Have(MadeUpBugs.SALT, Nodes.White));
            PutOnNode(rack, 3, Have(MadeUpBugs.FERN, Nodes.Red | Nodes.Blue));
            Assert.That(FiguresOf(0, 0), Is.EqualTo((6, 28)));
            Assert.That(FiguresOf(0, 1), Is.EqualTo((5, 22)));
            Assert.That(FiguresOf(0, 2), Is.EqualTo((2, 4)));
            Assert.That(FiguresOf(1, 0), Is.EqualTo((0, 0)));
        }

        [Test]
        public void AWildBugOnANodeCostsFourteen()
        {
            PutInSlot(rack, 0, 0, Have(MadeUpBugs.MOSS, RED));
            PutOnNode(rack, 1, Have(Bug.WILD, GREEN));
            Assert.That(FiguresOf(0, 0), Is.EqualTo((14, 56)));
        }

        [Test]
        public void AWildBugInASlotNeedsAWildOneOnEveryNode()
        {
            BoxedBug[] wild = Enumerable.Range(1, 8).Select(nodes => Have(Bug.WILD, (Nodes)(nodes * 2))).ToArray();
            PutInSlot(rack, 0, 0, wild[7]);
            for (int node = 0; node < Bug.NODES - 1; node++)
            {
                PutOnNode(rack, node, wild[node]);
            }

            PutOnNode(rack, 6, Have(MadeUpBugs.FERN, RED));
            Assert.That(FiguresOf(0, 0), Is.EqualTo((86, 0)));
            PutOnNode(rack, 6, wild[6]);
            Assert.That(FiguresOf(0, 0), Is.EqualTo((98, 392)));
        }

        [Test]
        public void TheFiguresFollowWhatComesOut()
        {
            BoxedBug salt = Have(MadeUpBugs.SALT, RED);
            PutInSlot(rack, 0, 0, Have(MadeUpBugs.MOSS, RED));
            PutOnNode(rack, 1, salt);
            Assert.That(FiguresOf(0, 0), Is.EqualTo((2, 12)));
            Devices.Free(Story, salt);
            Assert.That(FiguresOf(0, 0), Is.EqualTo((0, 0)));
        }

        [Test]
        public void ADeviceIsReadyWhenEverySlotsBugPutsSomethingOut()
        {
            PutInSlot(rack, 0, 0, Have(MadeUpBugs.MOSS, RED));
            Assert.That(State, Is.EqualTo(DeviceState.SlotIdle));
            PutOnNode(rack, 1, Have(MadeUpBugs.SALT, RED));
            Assert.That(State, Is.EqualTo(DeviceState.Ready));
            PutInSlot(rack, 0, 1, Have(MadeUpBugs.MOSS, GREEN));
            Assert.That(State, Is.EqualTo(DeviceState.SlotIdle));
        }

        [Test]
        public void ARowMayNotBeLeftOut()
        {
            PutInSlot(rack, 1, 2, Have(MadeUpBugs.MOSS, RED));
            Assert.That(State, Is.EqualTo(DeviceState.SlotIdle));
            PutOnNode(rack, 1, Have(MadeUpBugs.SALT, RED));
            Assert.That(State, Is.EqualTo(DeviceState.RowSkipped));
            PutInSlot(rack, 0, 1, Have(MadeUpBugs.FERN, RED));
            Assert.That(State, Is.EqualTo(DeviceState.Ready));
        }

        [Test]
        public void TheLastRowWithAFaultSaysTheState()
        {
            PutInSlot(rack, 0, 0, Have(MadeUpBugs.TAR, Nodes.White));
            PutInSlot(rack, 2, 0, Have(MadeUpBugs.RUST, RED));
            // Moss puts out nothing on white, the only node of the bug in the first row.
            PutOnNode(rack, 0, Have(MadeUpBugs.MOSS, GREEN));
            PutOnNode(rack, 1, Have(MadeUpBugs.SALT, RED));
            Assert.That(State, Is.EqualTo(DeviceState.RowSkipped));
        }

        [Test]
        public void ARowThatIsSkippedCountsWhereItIsEmpty()
        {
            PutInSlot(rack, 1, 0, Have(MadeUpBugs.TAR, Nodes.White));
            PutInSlot(rack, 2, 0, Have(MadeUpBugs.RUST, RED));
            // Moss puts out nothing on white, the only node of the bug in the second row.
            PutOnNode(rack, 0, Have(MadeUpBugs.MOSS, GREEN));
            PutOnNode(rack, 1, Have(MadeUpBugs.SALT, RED));
            Assert.That(State, Is.EqualTo(DeviceState.SlotIdle));
        }

        private DeviceState State => Devices.Look(rack).State;

        private (int, int) FiguresOf(int row, int column) =>
            (Devices.Look(rack).Slot(row, column).Cost, Devices.Look(rack).Slot(row, column).Output);
    }
}
