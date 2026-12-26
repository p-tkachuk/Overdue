using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Where a bug can sit, and what comes out when another one goes in.</summary>
    public sealed class SeatingTests : MystechTestBase
    {
        private Thing crate;
        private BoxedBug moss;
        private BoxedBug fern;

        [SetUp]
        public void Fill()
        {
            crate = Carry(MadeUpBugs.RATTLING_CRATE);
            moss = Have(MadeUpBugs.MOSS, Nodes.Red | Nodes.Green);
            fern = Have(MadeUpBugs.FERN, Nodes.Green | Nodes.Cyan);
        }

        [Test]
        public void ABugInAnOpenSlotSitsInTheDevice()
        {
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.Null);
            PutInSlot(crate, 0, 1, moss);
            Assert.That(InSlot(crate, 0, 1), Is.EqualTo(moss.Bug));
            Assert.That(moss.Device, Is.Not.EqualTo(0));
            Assert.That(moss.Device, Is.EqualTo(crate.Find(OwnValue.INSIDE).Whole));
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.SameAs(crate));
            Assert.That(Devices.HolderOf(Story.Party, fern), Is.Null);
        }

        [Test]
        public void AClosedSlotTakesNoBug() => IsRefused(Seat.InSlot(1, 1), moss, Seating.Closed);

        [Test]
        public void ANodeTakesABugWhenASlotsBugCoversIt()
        {
            IsRefused(Seat.OnNode(3), fern, Seating.NotCovered);
            PutInSlot(crate, 1, 0, moss);
            IsRefused(Seat.OnNode(4), fern, Seating.NotCovered);
            PutOnNode(crate, 3, fern);
            Assert.That(OnNode(crate, 3), Is.EqualTo(fern.Bug));
            Assert.That(fern.Device, Is.EqualTo(moss.Device));
        }

        [Test]
        public void EveryBugCoversTheMiddle()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 0, fern);
        }

        [Test]
        public void AWildBugInASlotCoversEveryNode()
        {
            PutInSlot(crate, 0, 0, Have(Bug.WILD, RED));
            Assert.That(Enumerable.Range(0, Bug.NODES).Select(Devices.Look(crate).Reaches), Is.All.True);
            PutOnNode(crate, 6, fern);
        }

        [Test]
        public void OppositesDoNotSitOnTwoNodes()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 0, fern);
            IsRefused(Seat.OnNode(1), Have(MadeUpBugs.CHALK, RED), Seating.Opposed);
            PutOnNode(crate, 1, Have(MadeUpBugs.TAR, RED));
            PutOnNode(crate, 3, Have(Bug.WILD, RED));
        }

        [Test]
        public void AnOppositeCountsAlsoWhenItWouldComeOutWithTheMove()
        {
            // Only the fern covers cyan, where its opposite sits.
            PutInSlot(crate, 0, 0, moss);
            PutInSlot(crate, 1, 0, fern);
            PutOnNode(crate, 4, Have(MadeUpBugs.CHALK, RED));
            IsRefused(Seat.OnNode(3), fern, Seating.Opposed);
        }

        [Test]
        public void ANodeThatIsNotCoveredIsNamedBeforeTheOpposite()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 0, fern);
            IsRefused(Seat.OnNode(2), Have(MadeUpBugs.CHALK, RED), Seating.NotCovered);
        }

        [Test]
        public void ABugCanTakeThePlaceOfItsOpposite()
        {
            BoxedBug chalk = Have(MadeUpBugs.CHALK, RED);
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 1, fern);
            PutOnNode(crate, 1, chalk);
            Assert.That(OnNode(crate, 1), Is.EqualTo(chalk.Bug));
            AreFree(fern);
        }

        [Test]
        public void ABugInASlotIsNoOpposite()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 0, Have(MadeUpBugs.TAR, RED));
        }

        [Test]
        public void ABugThatTakesAnothersSlotKeepsWhatBothCover()
        {
            BoxedBug atRed = Have(MadeUpBugs.SALT, RED);
            BoxedBug atGreen = Have(MadeUpBugs.SALT, GREEN);
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 1, atRed);
            PutOnNode(crate, 3, atGreen);
            PutInSlot(crate, 0, 0, fern);
            Assert.That(OnNode(crate, 3), Is.EqualTo(atGreen.Bug));
            Assert.That(OnNode(crate, 1), Is.Null);
            AreFree(moss, atRed);
        }

        [Test]
        public void ABugThatChangesItsSlotKeepsWhatItCovers()
        {
            BoxedBug atRed = Have(MadeUpBugs.SALT, RED);
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 1, atRed);
            PutInSlot(crate, 1, 0, moss);
            Assert.That(InSlot(crate, 0, 0), Is.Null);
            Assert.That(InSlot(crate, 1, 0), Is.EqualTo(moss.Bug));
            Assert.That(OnNode(crate, 1), Is.EqualTo(atRed.Bug));
        }

        [Test]
        public void ABugCannotLeaveItsSlotForANodeThatOnlyItCovers()
        {
            PutInSlot(crate, 0, 0, moss);
            IsRefused(Seat.OnNode(1), moss, Seating.NotCovered);
            Assert.That(InSlot(crate, 0, 0), Is.EqualTo(moss.Bug));
            PutInSlot(crate, 0, 1, fern);
            PutOnNode(crate, 3, moss);
            Assert.That(InSlot(crate, 0, 0), Is.Null);
        }

        [Test]
        public void ABugLeavesTheOtherDeviceWithWhatOnlyItCovered()
        {
            Thing rack = Carry(MadeUpBugs.RACK);
            BoxedBug atRed = Have(MadeUpBugs.SALT, RED);
            BoxedBug atGreen = Have(MadeUpBugs.SALT, GREEN);
            PutInSlot(rack, 0, 0, moss);
            PutInSlot(rack, 0, 1, fern);
            PutOnNode(rack, 1, atRed);
            PutOnNode(rack, 3, atGreen);
            PutInSlot(crate, 0, 0, moss);
            Assert.That(InSlot(rack, 0, 0), Is.Null);
            Assert.That(OnNode(rack, 1), Is.Null);
            Assert.That(OnNode(rack, 3), Is.EqualTo(atGreen.Bug));
            AreFree(atRed);
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.SameAs(crate));
            Assert.That(Devices.HolderOf(Story.Party, atGreen), Is.SameAs(rack));
        }

        [Test]
        public void ABugThatIsRefusedStaysInTheOtherDevice()
        {
            Thing rack = Carry(MadeUpBugs.RACK);
            PutInSlot(rack, 0, 0, moss);
            IsRefused(Seat.OnNode(1), moss, Seating.NotCovered);
            Assert.That(InSlot(rack, 0, 0), Is.EqualTo(moss.Bug));
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.SameAs(rack));
        }

        [Test]
        public void ABugThatIsPutWhereItSitsStays()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 3, fern);
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 3, fern);
            Assert.That((InSlot(crate, 0, 0), OnNode(crate, 3)), Is.EqualTo(((Bug?)moss.Bug, (Bug?)fern.Bug)));
            Assert.That(Devices.HolderOf(Story.Party, fern), Is.SameAs(crate));
        }

        [Test]
        public void ABugIsTakenOutOfItsSlotWithWhatItCovered()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 3, fern);
            Devices.TakeOut(Story, crate, Seat.InSlot(0, 0));
            Assert.That((InSlot(crate, 0, 0), OnNode(crate, 3)), Is.EqualTo(((Bug?)null, (Bug?)null)));
            AreFree(moss, fern);
        }

        [Test]
        public void ABugIsTakenFromItsNodeAlone()
        {
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 3, fern);
            Assert.That(Devices.Free(Story, fern), Is.True);
            Assert.That(Devices.Free(Story, fern), Is.False);
            Assert.That(OnNode(crate, 3), Is.Null);
            Assert.That(InSlot(crate, 0, 0), Is.EqualTo(moss.Bug));
            AreFree(fern);
        }

        [Test]
        public void AnEmptySeatGivesNothing()
        {
            Devices.TakeOut(Story, crate, Seat.OnNode(2));
            Devices.TakeOut(Story, crate, Seat.InSlot(3, 2));
            Assert.That(Devices.Look(crate).State, Is.EqualTo(DeviceState.SlotsEmpty));
        }

        [Test]
        public void ADeviceIsEmptied()
        {
            PutInSlot(crate, 0, 0, moss);
            PutInSlot(crate, 1, 0, Have(MadeUpBugs.SALT, RED));
            PutOnNode(crate, 3, fern);
            Devices.Empty(Story, crate);
            Assert.That(Devices.Look(crate).State, Is.EqualTo(DeviceState.SlotsEmpty));
            Assert.That(OnNode(crate, 3), Is.Null);
            Assert.That(Devices.Look(crate).Slot(1, 0).IsOpen, Is.True);
            AreFree(moss, fern, Story.Bugs.Of(MadeUpBugs.SALT).Single());
        }

        [Test]
        public void ADevicesOwnBugIsGoneWhenItComesOut()
        {
            Thing sealedCrate = Carry(MadeUpBugs.SEALED_CRATE);
            Devices.TakeOut(Story, sealedCrate, Seat.OnNode(3));
            Assert.That(OnNode(sealedCrate, 3), Is.Null);
            Assert.That(OnNode(sealedCrate, 0), Is.Not.Null);
            Assert.That(BugsInTheBox(), Is.EqualTo(2));
        }

        [Test]
        public void ASlotIsOpenedAndClosed()
        {
            Devices.SetOpen(Story, crate, 3, 2, true);
            PutInSlot(crate, 3, 2, moss);
            PutOnNode(crate, 3, fern);
            Devices.SetOpen(Story, crate, 3, 2, true);
            Assert.That(InSlot(crate, 3, 2), Is.EqualTo(moss.Bug));
            Devices.SetOpen(Story, crate, 3, 2, false);
            Assert.That(Devices.Look(crate).Slot(3, 2).IsOpen, Is.False);
            Assert.That(InSlot(crate, 3, 2), Is.Null);
            AreFree(moss, fern);
        }

        [Test]
        public void WhatWasLookedAtStaysAsItWas()
        {
            Device before = Devices.Look(crate);
            PutInSlot(crate, 0, 0, moss);
            Assert.That(before.Slot(0, 0).Bug, Is.Null);
        }

        // Nothing changes: neither the device nor the bug.
        private void IsRefused(Seat seat, BoxedBug bug, Seating why)
        {
            int device = bug.Device;
            Bug? before = Devices.Look(crate).At(seat);
            Assert.That(Devices.CanPut(crate, seat, bug), Is.EqualTo(why));
            Assert.That(Devices.Put(Story, crate, seat, bug), Is.EqualTo(why));
            Assert.That(Devices.Look(crate).At(seat), Is.EqualTo(before));
            Assert.That(bug.Device, Is.EqualTo(device));
        }
    }
}
