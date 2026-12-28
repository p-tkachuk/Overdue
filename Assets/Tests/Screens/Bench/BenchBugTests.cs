using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Bugs are looked at, picked up and put into the device by clicks.</summary>
    [TestFixture]
    public sealed class BenchBugTests
    {
        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void PointingAtTheBoxChooses()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(3, Nodes.Red);
            stage.Open();
            stage.Desk.Say("before", 2f);

            stage.PointAt(stage.PlaceOf(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));
            Assert.That(stage.Told, Is.EqualTo(" | "));

            stage.Desk.Say("before", 2f);
            stage.Frame();
            Assert.That(stage.Desk.Notice, Is.EqualTo("before 2"), "only when he comes to it");
            stage.PointAt(BenchSpot.InBox(0, 5));
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"), "nothing is there");
            Assert.That(stage.Desk.Notice, Is.Null);
            stage.PointAt(stage.PlaceOf(other));
            Assert.That(stage.Bench.Chosen, Is.SameAs(other));
        }

        [Test]
        public void AClickOnTheChosenOnePicksItUp()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();

            stage.Click(stage.PlaceOf(bug));
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Ant). 2 | "));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((false, false)));

            stage.PointAt(BenchSpot.On(Seat.OnNode(0)));
            stage.PointAt(BenchSpot.InBox(0, 3));
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"), "he looks at nothing else");
            Assert.That(stage.Desk.Notice, Is.EqualTo("PickedUp(Ant). 2"));
        }

        [Test]
        public void WhatHeComesToCountsBeforeTheClick()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(BenchSpot.InBox(0, 3));

            stage.PressAt(stage.PlaceOf(bug));
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"), "he came and clicked in one frame");
        }

        [Test]
        public void ClicksOnASlotChooseThenPickUp()
        {
            BoxedBug bug = stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(2, 1));
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            stage.Add(4, Nodes.None, stage.Big, Seat.OnNode(0));
            stage.Open();
            BenchSpot slot = BenchSpot.On(Seat.InSlot(2, 1));

            stage.PointAt(slot);
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(0, 0)));
            stage.Click(slot);
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(2, 1)));
            Assert.That(stage.Told, Is.EqualTo(" | "));

            stage.Click(slot);
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Ant)RemovingItFromItsHost. 2 | "));
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(2, 1)), Is.Null);
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(0, 0)), "another slot with a bug");
            Assert.That(bug, Is.SameAs(stage.Bench.Carried));
        }

        [Test]
        public void PointingAtANodeChooses()
        {
            stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(1, 0));
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(2, 0));
            BoxedBug bug = stage.Add(2, Nodes.Red, stage.Big, Seat.OnNode(0));
            stage.Open();
            stage.Click(BenchSpot.On(Seat.InSlot(2, 0)));
            stage.Click(BenchSpot.InBox(5, 5));

            stage.PointAt(BenchSpot.On(Seat.OnNode(0)));
            Assert.That(stage.Bench.Chosen, Is.SameAs(bug));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(2, 0)), "a node leaves the slot");
            stage.Press();
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(2, 0)));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Cicada)RemovingItFromItsHost. 2 | "));
        }

        [Test]
        public void ABugOfAnotherDeviceComesOutThere()
        {
            stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(1, 0));
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            BoxedBug bug = stage.Add(2, Nodes.None, stage.Small, Seat.InSlot(0, 0));
            stage.Open();
            stage.Click(BenchSpot.On(Seat.InSlot(1, 0)));

            stage.Take(bug);
            Assert.That(stage.Desk.Notice, Is.EqualTo("PickedUp(Cicada)RemovingItFromItsHost. 2"));
            Assert.That(stage.Rules.On(stage.Small, Seat.InSlot(0, 0)), Is.Null);
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(1, 0)));
        }

        [Test]
        public void HePutsItBackInTheBox()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.Click(BenchSpot.InBox(6, 6));
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));
            Assert.That(stage.Told, Is.EqualTo(" | "));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));

            stage.Click(stage.PlaceOf(bug));
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
        }

        [Test]
        public void HePutsItOnANode()
        {
            stage.Add(0, Nodes.Red, stage.Big, Seat.InSlot(0, 0));
            BoxedBug bug = stage.Add(1, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.Click(BenchSpot.On(Seat.OnNode(1)));
            Assert.That(stage.Rules.On(stage.Big, Seat.OnNode(1)), Is.SameAs(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, Bee 1"));
            Assert.That(stage.Told, Is.EqualTo(" | okay"), "that it was placed is taken back at once");
            Assert.That(stage.Bench.Filled, Is.EqualTo(Seat.OnNode(1)));
            Assert.That(stage.Bench.FilledAt, Is.EqualTo(stage.Now - BenchStage.FRAME).Within(1e-6));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
        }

        [Test]
        public void ANodeRefuses()
        {
            stage.Add(0, Nodes.Red, stage.Big, Seat.InSlot(0, 0));
            stage.Add(1, Nodes.None, stage.Big, Seat.OnNode(0));
            BoxedBug bug = stage.Add(4, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.Click(BenchSpot.On(Seat.OnNode(2)));
            Assert.That(stage.Told, Is.EqualTo("CantPlaceNode(Earwig) 2 | failure"));
            stage.Click(BenchSpot.On(Seat.OnNode(1)));
            Assert.That(stage.Told, Is.EqualTo("CantPlaceOpposite(Earwig, Bee) 2 | failure"));
            Assert.That(stage.InHand, Is.EqualTo("Earwig 1, Earwig 1"));
            Assert.That(stage.Bench.Filled, Is.Null);
        }

        [Test]
        public void HeExchangesTheBugOnANode()
        {
            stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            BoxedBug old = stage.Add(1, Nodes.All & ~Nodes.Red, stage.Big, Seat.OnNode(0));
            BoxedBug bug = stage.Add(4, Nodes.All);
            stage.Open();
            stage.Take(bug);
            Assert.That(stage.Leaf.IsDim, Is.True);

            stage.Click(BenchSpot.On(Seat.OnNode(0)));
            Assert.That(stage.Rules.On(stage.Big, Seat.OnNode(0)), Is.SameAs(bug));
            Assert.That((stage.Bench.Carried, stage.Bench.Chosen), Is.EqualTo((old, old)));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Bee). 2 | okay"));
            Assert.That(stage.Leaf.IsDim, Is.False);
            Assert.That(stage.Bench.Filled, Is.EqualTo(Seat.OnNode(0)));
        }

        [Test]
        public void HePutsItInASlot()
        {
            stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            BoxedBug bug = stage.Add(1, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.Click(BenchSpot.On(Seat.InSlot(2, 2)));
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(2, 2)), Is.SameAs(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That(stage.Told, Is.EqualTo("PlacedInHost(Bee) 2 | okay"));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(2, 2)));
            Assert.That(stage.Bench.Filled, Is.EqualTo(Seat.InSlot(2, 2)));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
        }

        [Test]
        public void HeExchangesTheBugInASlot()
        {
            BoxedBug old = stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(1, 1));
            stage.Add(2, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            BoxedBug bug = stage.Add(Bug.WILD, Nodes.None);
            stage.Open();
            stage.Take(bug);
            Assert.That(stage.Bin.IsDim, Is.True);

            stage.Click(BenchSpot.On(Seat.InSlot(1, 1)));
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(1, 1)), Is.SameAs(bug));
            Assert.That((stage.Bench.Carried, stage.Bench.Chosen), Is.EqualTo((old, old)));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Ant). 2 | okay"));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(1, 1)));
            Assert.That(stage.Bin.IsDim, Is.False);
            Assert.That(stage.Bench.Filled, Is.EqualTo(Seat.InSlot(1, 1)));
        }

        [Test]
        public void ItMovesWithinTheDevice()
        {
            stage.Add(1, Nodes.Red, stage.Big, Seat.InSlot(2, 0));
            BoxedBug bug = stage.Add(0, Nodes.Red, stage.Big, Seat.InSlot(0, 0));
            BoxedBug onNode = stage.Add(2, Nodes.None, stage.Big, Seat.OnNode(1));
            stage.Open();
            stage.Drag(BenchSpot.On(Seat.InSlot(0, 0)), BenchSpot.On(Seat.InSlot(1, 0)));

            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(1, 0)), Is.SameAs(bug));
            Assert.That(stage.Rules.On(stage.Big, Seat.OnNode(1)), Is.SameAs(onNode), "the other slot covers it");
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(1, 0)));
        }

        [Test]
        public void WithABugInHandHeLooksAtNothingElse()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            stage.Open();
            stage.Take(bug);

            stage.PointAt(BenchSpot.On(Seat.OnNode(0)));
            stage.PointAt(BenchSpot.On(Seat.InSlot(0, 0)));
            stage.PointAt(BenchSpot.InBox(1, 0));
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
            Assert.That(stage.Bench.Chosen, Is.SameAs(bug));
        }

        [Test]
        public void TheLeafAndTheBinGoByTheBugInHand()
        {
            BoxedBug wild = stage.Add(Bug.WILD, Nodes.Red), full = stage.Add(0, Nodes.All);
            BoxedBug nearly = stage.Add(1, Nodes.All & ~Nodes.Blue);
            stage.Open();

            stage.Take(wild);
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
            stage.Click(BenchSpot.InBox(5, 5));
            stage.Take(full);
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, false)));
            stage.Click(BenchSpot.InBox(5, 5));
            stage.Take(nearly);
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((false, false)));
            stage.Click(BenchSpot.InBox(5, 5));
            stage.Desk.Story.Bugs.Petals = 0;
            stage.Take(nearly);
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, false)));
        }
    }
}
