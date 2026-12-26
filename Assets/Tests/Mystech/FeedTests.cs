using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Petals, and what they do.</summary>
    public sealed class FeedTests : MystechTestBase
    {
        [Test]
        public void APetalIsCarriedAndCounted()
        {
            Bugs.AddPetal(Story);
            Bugs.AddPetal(Story);
            Assert.That((Story.Party.Count(BugBox.PETAL), Story.Bugs.Petals), Is.EqualTo((2, 2)));
        }

        [Test]
        public void TheCountOfTheBoxFollowsWhatIsCarried()
        {
            Story.Bugs.Petals = 9;
            Bugs.AddPetal(Story);
            Assert.That(Story.Bugs.Petals, Is.EqualTo(1));
        }

        [Test]
        public void AFedBugHasANodeMoreAndAPetalIsGone()
        {
            Petals(3);
            BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.Fed));
            Assert.That((bug.Bug.Count, bug.Bug.Has(1), bug.Bug.Kind), Is.EqualTo((3, true, MadeUpBugs.MOSS)));
            Assert.That((Story.Party.Count(BugBox.PETAL), Story.Bugs.Petals), Is.EqualTo((2, 2)));
        }

        [Test]
        public void AFedBugGetsItsPlaceInTheBox()
        {
            Petals(1);
            Have(MadeUpBugs.MOSS, RED);
            BoxedBug bug = Have(MadeUpBugs.MOSS, Nodes.White);
            Have(MadeUpBugs.MOSS, GREEN);
            Bugs.Feed(Story, bug);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS).Select(one => one.Bug.Count), Is.EqualTo(new[] { 2, 2, 2 }));
            Assert.That(NodesOf(MadeUpBugs.MOSS), Is.Ordered.Descending);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS), Does.Contain(bug));
        }

        [Test]
        public void ANodeThatTheBugHasGivesOneBesideItToEitherSide()
        {
            // Red is there already: when it is drawn, one of its two neighbours comes in its place.
            const int TIMES = 3000;
            (int yellow, int purple) = (0, 0);
            for (int time = 0; time < TIMES; time++)
            {
                Story = new Story();
                Petals(1);
                BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
                Bugs.Feed(Story, bug);
                yellow += bug.Bug.Has(2) ? 1 : 0;
                purple += bug.Bug.Has(6) ? 1 : 0;
            }

            Assert.That(yellow / (double)TIMES, Is.EqualTo(0.25).Within(0.045));
            Assert.That(purple / (double)TIMES, Is.EqualTo(0.25).Within(0.045));
        }

        [Test]
        public void ABugDoesNotGrowIntoAnotherOne()
        {
            for (int time = 0; time < 50; time++)
            {
                Story = new Story();
                Petals(1);
                BoxedBug bug = Have(MadeUpBugs.MOSS, Nodes.White);
                foreach (Nodes node in new[] { Nodes.Red, Nodes.Yellow, Nodes.Cyan, Nodes.Blue, Nodes.Purple })
                {
                    Have(MadeUpBugs.MOSS, node);
                }

                Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.Fed));
                Assert.That(bug.Bug.Nodes, Is.EqualTo(GREEN));
            }
        }

        [Test]
        public void ABugThatCouldOnlyBecomeAnotherOneIsNotFed()
        {
            Petals(2);
            BoxedBug bug = Have(MadeUpBugs.MOSS, Nodes.All & ~Nodes.Red & ~Nodes.Yellow);
            Have(MadeUpBugs.MOSS, Nodes.All & ~Nodes.Red);
            Have(MadeUpBugs.MOSS, Nodes.All & ~Nodes.Yellow);
            IsRefused(bug, Feeding.LikeAnother, 2);
        }

        [Test]
        public void ABugWithAllNodesIsFull()
        {
            Petals(1);
            IsRefused(Have(MadeUpBugs.MOSS, Nodes.All), Feeding.Full, 1);
            IsRefused(Have(Bug.WILD, RED), Feeding.Full, 1);
        }

        [Test]
        public void ABugWithSixNodesGetsTheLast()
        {
            Petals(1);
            BoxedBug bug = Have(MadeUpBugs.MOSS, Nodes.All & ~Nodes.Blue);
            Bugs.Feed(Story, bug);
            Assert.That(bug.Bug.Nodes, Is.EqualTo(Nodes.All));
        }

        [Test]
        public void WithoutAPetalNoBugIsFed()
        {
            BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
            IsRefused(bug, Feeding.NoPetal, 0);
            Story.Bugs.Petals = 1;
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.NoPetal));
        }

        [Test]
        public void PetalsThatTheBoxDoesNotCountFeedNobody()
        {
            BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
            Story.Party.Things.Add(new Thing(BugBox.PETAL, 3));
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.NoPetal));
            Story.Bugs.Petals = 1;
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.Fed));
            Assert.That((Story.Party.Count(BugBox.PETAL), Story.Bugs.Petals), Is.EqualTo((2, 2)));
        }

        [Test]
        public void TheFirstReasonForARefusalCounts()
        {
            BoxedBug bug = Have(MadeUpBugs.MOSS, Nodes.All & ~Nodes.Red);
            BoxedBug full = Have(MadeUpBugs.MOSS, Nodes.All);
            Assert.That(Bugs.Feed(Story, full), Is.EqualTo(Feeding.Full));
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.NoPetal));
        }

        [Test]
        public void ABugComesOutOfItsDeviceToBeFed()
        {
            Petals(1);
            Thing crate = Carry(MadeUpBugs.CRATE);
            BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(crate, 0, 0, bug);
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(Feeding.Fed));
            Assert.That(InSlot(crate, 0, 0), Is.Null);
            AreFree(bug);
        }

        [Test]
        public void ABugThatIsRefusedStaysInItsDevice()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            BoxedBug bug = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(crate, 0, 0, bug);
            Bugs.Feed(Story, bug);
            Assert.That(InSlot(crate, 0, 0), Is.EqualTo(bug.Bug));
            Assert.That(Devices.HolderOf(Story.Party, bug), Is.SameAs(crate));
        }

        private void Petals(int count) =>
            Enumerable.Range(0, count).ToList().ForEach(_ => Bugs.AddPetal(Story));

        private void IsRefused(BoxedBug bug, Feeding why, int petals)
        {
            Bug before = bug.Bug;
            Assert.That(Bugs.Feed(Story, bug), Is.EqualTo(why));
            Assert.That(bug.Bug, Is.EqualTo(before));
            Assert.That((Story.Party.Count(BugBox.PETAL), Story.Bugs.Petals), Is.EqualTo((petals, petals)));
        }
    }
}
