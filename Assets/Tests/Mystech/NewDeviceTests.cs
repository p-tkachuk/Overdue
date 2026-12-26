using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a device is by its record, and which there are.</summary>
    public sealed class NewDeviceTests : MystechTestBase
    {
        [Test]
        public void ANewDeviceHasTheSlotsOfItsRecordOpen()
        {
            Device crate = Devices.Look(new Thing(MadeUpBugs.RATTLING_CRATE));
            Assert.That(OpenSlots(crate), Is.EqualTo(new[] { (0, 0), (0, 1), (1, 0) }));
            Assert.That(OpenSlots(Devices.Look(new Thing(MadeUpBugs.RACK))), Has.Length.EqualTo(9));
        }

        [Test]
        public void TheDigitOfASlotIsItsRowAndTheLetterItsColumn()
        {
            Data.Add("Tall Crate", "mystech", ("Function1c", "open"), ("Function3a", "open"), ("Function3b", "open"));
            Assert.That(
                OpenSlots(Devices.Look(new Thing("Tall Crate"))), Is.EqualTo(new[] { (0, 2), (2, 0), (2, 1) }));
        }

        [Test]
        public void ANewDeviceIsEmpty()
        {
            Device crate = Devices.Look(new Thing(MadeUpBugs.CRATE));
            Assert.That(AllSeats().Select(crate.At), Is.All.Null);
            Assert.That(crate.State, Is.EqualTo(DeviceState.SlotsEmpty));
        }

        [Test]
        public void ARecordCanBringBugs()
        {
            Device sealedCrate = Devices.Look(new Thing(MadeUpBugs.SEALED_CRATE));
            Assert.That(OpenSlots(sealedCrate), Is.EqualTo(new[] { (0, 0) }));
            Assert.That(
                sealedCrate.Slot(0, 0).Bug,
                Is.EqualTo(new Bug(MadeUpBugs.MOSS, Nodes.White | Nodes.Yellow | Nodes.Green)));
            Assert.That(sealedCrate.OnNode(3), Is.EqualTo(new Bug(MadeUpBugs.FERN, Nodes.All)));
            Assert.That(sealedCrate.OnNode(0), Is.EqualTo(new Bug(MadeUpBugs.MOSS, Nodes.White)));
            Assert.That(sealedCrate.OnNode(2), Is.Null);
        }

        [Test]
        public void ABugOfARecordHasTheFirstNodes()
        {
            Data.Add("Third Crate", "mystech", ("Function1a", "RustBug,blue,red"), ("HexNodeBlue", "RustBug,3"));
            Assert.That(
                Devices.Look(new Thing("Third Crate")).OnNode(5),
                Is.EqualTo(new Bug(MadeUpBugs.RUST, Nodes.White | Nodes.Red | Nodes.Yellow)));
        }

        [Test]
        public void ANewDeviceWithBugsHasFigures()
        {
            // Seven ferns for 4 and half as much again on green, and moss on white puts out nothing.
            DeviceSlot slot = Devices.Look(new Thing(MadeUpBugs.SEALED_CRATE)).Slot(0, 0);
            Assert.That((slot.Cost, slot.Output), Is.EqualTo((8, 42)));
            Assert.That(Devices.Look(new Thing(MadeUpBugs.SEALED_CRATE)).State, Is.EqualTo(DeviceState.Ready));
        }

        [Test]
        public void OtherThingsAreNoDevices()
        {
            Assert.That(Devices.Look(new Thing(MadeUpBugs.KETTLE)), Is.Null);
            Assert.That(Devices.Look(new Thing("Nothing")), Is.Null);
            Assert.That(Devices.Look(null), Is.Null);
            BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
            Assert.That(
                Devices.Put(Story, Carry(MadeUpBugs.KETTLE), Seat.InSlot(0, 0), bug), Is.EqualTo(Seating.NoDevice));
        }

        [Test]
        public void DevicesWithBugsOfTheirOwnAreFixed()
        {
            Assert.That(Devices.IsFixed(new Thing(MadeUpBugs.SEALED_CRATE)), Is.True);
            Assert.That(Devices.IsFixed(new Thing(MadeUpBugs.CRATE)), Is.False);
        }

        [Test]
        public void TheBenchHasTheDevicesCarriedAndThenThoseWorn()
        {
            var member = new Member("Ada");
            var other = new Member("Bert");
            Story.Party.Others.Add(other);
            Story.Party.Members.Add(member);
            Thing ofOther = Wear(MadeUpBugs.CRATE, other);
            Thing ofMember = Wear(MadeUpBugs.RACK, member);
            Wear(MadeUpBugs.KETTLE, member);
            Wear(MadeUpBugs.SEALED_CRATE, member);
            Carry(MadeUpBugs.KETTLE);
            Carry(MadeUpBugs.SEALED_CRATE);
            Thing first = Carry(MadeUpBugs.RATTLING_CRATE);
            Thing second = Carry(MadeUpBugs.CRATE);
            Assert.That(Devices.ForBench(Story.Party), Is.EqualTo(new[] { first, second, ofMember, ofOther }));
        }

        private static (int, int)[] OpenSlots(Device device) => (
            from row in Enumerable.Range(0, Device.ROWS)
            from column in Enumerable.Range(0, Device.COLUMNS)
            where device.Slot(row, column).IsOpen
            select (row, column)).ToArray();

        private static Seat[] AllSeats() => Enumerable.Range(0, Bug.NODES).Select(Seat.OnNode).Concat(
            from row in Enumerable.Range(0, Device.ROWS)
            from column in Enumerable.Range(0, Device.COLUMNS)
            select Seat.InSlot(row, column)).ToArray();
    }
}
