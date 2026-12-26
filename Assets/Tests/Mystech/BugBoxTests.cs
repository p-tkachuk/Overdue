using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The order of the box and its room, and what the debug menu does with it.</summary>
    public sealed class BugBoxTests : MystechTestBase
    {
        [Test]
        public void LargerBugsStandFirstAndThenThoseWithTheHigherNodes()
        {
            Have(MadeUpBugs.MOSS, RED);
            Have(MadeUpBugs.MOSS, Nodes.White);
            Have(MadeUpBugs.MOSS, Nodes.Purple);
            Have(MadeUpBugs.MOSS, Nodes.Red | Nodes.Yellow);
            Have(MadeUpBugs.MOSS, Nodes.Yellow | Nodes.Green | Nodes.Cyan);
            Assert.That(NodesOf(MadeUpBugs.MOSS), Is.EqualTo(new[]
            {
                Nodes.White | Nodes.Yellow | Nodes.Green | Nodes.Cyan, Nodes.White | Nodes.Red | Nodes.Yellow,
                Nodes.White | Nodes.Purple, RED, Nodes.White,
            }));
        }

        [Test]
        public void WildBugsStandInTheOrderOfTheirOwnNodes()
        {
            Have(Bug.WILD, Nodes.Purple);
            Have(Bug.WILD, Nodes.Red | Nodes.Yellow);
            Assert.That(NodesOf(Bug.WILD).Last(), Is.EqualTo(Nodes.White | Nodes.Purple));
        }

        [Test]
        public void TheBoxHasNoBugTwice()
        {
            Have(MadeUpBugs.MOSS, RED);
            Assert.That(Bugs.Add(Story, new Bug(MadeUpBugs.MOSS, Nodes.Red)), Is.Null);
            Assert.That(Bugs.Add(Story, new Bug(MadeUpBugs.FERN, Nodes.Red)), Is.Not.Null);
            Assert.That(BugsInTheBox(), Is.EqualTo(2));
        }

        [Test]
        public void TheBoxHasRoomForEightOfAKind()
        {
            for (int nodes = 1; nodes <= 8; nodes++)
            {
                Have(MadeUpBugs.MOSS, (Nodes)(nodes * 2));
            }

            Assert.That(Bugs.Add(Story, new Bug(MadeUpBugs.MOSS, Nodes.All)), Is.Null);
            Assert.That(BugsInTheBox(), Is.EqualTo(BugBox.PLACES));
        }

        [Test]
        public void AWildBugIsAddedWithTheNodesAsked() =>
            Assert.That(Have(Bug.WILD, Nodes.Green).Bug.Nodes, Is.EqualTo(GREEN));

        [Test]
        public void ABugThatIsReleasedIsGone()
        {
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            BoxedBug other = Have(MadeUpBugs.MOSS, GREEN);
            Bugs.Release(Story, moss);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS), Is.EqualTo(new[] { other }));
        }

        [Test]
        public void ABugThatIsReleasedComesOutOfItsDevice()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            BoxedBug fern = Have(MadeUpBugs.FERN, RED);
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 1, fern);
            Bugs.Release(Story, moss);
            Assert.That(InSlot(crate, 0, 0), Is.Null);
            Assert.That(OnNode(crate, 1), Is.Null);
            AreFree(fern);
        }

        [Test]
        public void AChangedBugStaysTheSameAndGetsItsPlace()
        {
            BoxedBug small = Have(MadeUpBugs.MOSS, Nodes.White);
            BoxedBug large = Have(MadeUpBugs.MOSS, RED);
            Assert.That(Bugs.Change(Story, small, Nodes.Yellow | Nodes.Green), Is.True);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS), Is.EqualTo(new[] { small, large }));
            Assert.That(small.Bug.Nodes, Is.EqualTo(Nodes.White | Nodes.Yellow | Nodes.Green));
        }

        [Test]
        public void ABugIsNotChangedIntoAnother()
        {
            BoxedBug one = Have(MadeUpBugs.MOSS, RED);
            Have(MadeUpBugs.MOSS, GREEN);
            Assert.That(Bugs.Change(Story, one, Nodes.Green), Is.False);
            Assert.That(one.Bug.Nodes, Is.EqualTo(RED));
            Assert.That(Bugs.Change(Story, one, Nodes.Red), Is.True);
        }

        [Test]
        public void AChangedBugKeepsItsSeatAndLosesWhatItCoversNoMore()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            BoxedBug moss = Have(MadeUpBugs.MOSS, Nodes.Red | Nodes.Green);
            BoxedBug atRed = Have(MadeUpBugs.FERN, RED);
            BoxedBug atGreen = Have(MadeUpBugs.FERN, GREEN);
            PutInSlot(crate, 0, 0, moss);
            PutOnNode(crate, 1, atRed);
            PutOnNode(crate, 3, atGreen);
            Bugs.Change(Story, moss, Nodes.Green | Nodes.Blue);
            Assert.That(InSlot(crate, 0, 0), Is.EqualTo(moss.Bug));
            Assert.That(OnNode(crate, 1), Is.Null);
            Assert.That(OnNode(crate, 3), Is.EqualTo(atGreen.Bug));
            Assert.That((atRed.Device == 0, atGreen.Device == moss.Device), Is.EqualTo((true, true)));
            // Two nodes of a fern with 4 each, and green makes half as much again of it.
            DeviceSlot slot = Devices.Look(crate).Slot(0, 0);
            Assert.That((slot.Cost, slot.Output), Is.EqualTo((2, 12)));
        }
    }
}
