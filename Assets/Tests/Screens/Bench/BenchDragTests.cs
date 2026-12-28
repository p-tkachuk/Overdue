using System.Numerics;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The player drags bugs from place to place while he holds the button of the mouse down.</summary>
    [TestFixture]
    public sealed class BenchDragTests
    {
        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void HeDragsABugFromTheBox()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();

            stage.Drag(stage.PlaceOf(bug), Slot(0, 0));
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(0, 0)), Is.SameAs(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That(stage.Told, Is.EqualTo("PlacedInHost(Ant) 2 | okay"));
        }

        [Test]
        public void WithoutAMoveItIsAClick()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));

            stage.Press();
            stage.Frame();
            stage.LetGo();
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));

            stage.PointAt(BenchSpot.InBox(3, 3));
            stage.Press();
            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));
        }

        [Test]
        public void AMoveOnThePlaceIsEnough()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));

            stage.Press();
            stage.Move(3);
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"), "dropped where it was");
        }

        [Test]
        public void HalfAPixelIsNoMove()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(new Vector2(190.1f, 175.1f));

            stage.Press();
            stage.PointAt(new Vector2(190.8f, 175.9f));
            stage.LetGo();
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
        }

        [Test]
        public void HeDragsFromASlotWithoutChoosingFirst()
        {
            BoxedBug bug = stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            stage.Open();
            stage.PointAt(Slot(0, 0));
            stage.Press();
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));

            stage.Move(2);
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
            Assert.That(stage.Desk.Notice, Is.EqualTo("PickedUp(Ant)RemovingItFromItsHost. 2"));
            Assert.That(stage.HelpAt(BenchSpot.Leaf), Is.EqualTo("FeedThisALifeflowerPetal(Ant)"), "at once");
            stage.PointAt(stage.PlaceOf(bug));
            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));
        }

        [Test]
        public void HeDragsFromANode()
        {
            stage.Add(0, Nodes.Red, stage.Big, Seat.InSlot(0, 0));
            BoxedBug bug = stage.Add(1, Nodes.None, stage.Big, Seat.OnNode(0));
            stage.Open();

            stage.Drag(BenchSpot.On(Seat.OnNode(0)), BenchSpot.On(Seat.OnNode(1)));
            Assert.That(stage.Rules.On(stage.Big, Seat.OnNode(0)), Is.Null);
            Assert.That(stage.Rules.On(stage.Big, Seat.OnNode(1)), Is.SameAs(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, Bee 1"));
        }

        [Test]
        public void WhatIsRefusedStaysInHisHand()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();

            stage.Drag(stage.PlaceOf(bug), BenchSpot.On(Seat.OnNode(0)));
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
            Assert.That(stage.Told, Is.EqualTo("CantPlaceNode(Ant) 2 | failure"));
        }

        [Test]
        public void HeComesAndLetsGoInTheSameFrame()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(1, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));
            stage.Press();
            stage.Move(3);

            stage.LetGoAt(stage.PlaceOf(other));
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"), "he has come before he drops");
        }

        [Test]
        public void HeDropsItNowhere()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));
            stage.Press();
            stage.PointAt(BenchStage.NOWHERE);
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));

            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
            Assert.That(stage.Desk.Notice, Is.EqualTo("PickedUp(Ant). 2"));
        }

        [Test]
        public void AnEmptyHandDropsNothing()
        {
            BoxedBug bug = stage.Add(0, Nodes.Red), other = stage.Add(1, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));
            stage.Press();
            stage.PointAt(Slot(0, 0));
            stage.Key("ENTER");
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(0, 0)), Is.SameAs(bug), "while the button is down");
            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, none"), "he does not look at the slot");
            Assert.That(stage.Desk.Notice, Is.EqualTo("PlacedInHost(Ant) 2"));

            stage.PointAt(stage.PlaceOf(other));
            stage.Press();
            stage.PointAt(BenchSpot.On(Seat.OnNode(0)));
            stage.Key("ENTER");
            stage.PointAt(BenchStage.NOWHERE);
            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, Bee 1"), "he does not let go of whom he looks at");
        }

        [Test]
        public void HeDropsItOnAButton()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));
            stage.Press();
            stage.PointAt(stage.NextArrow);
            stage.LetGo();

            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That(stage.Bench.Device, Is.SameAs(stage.Big));
        }

        [Test]
        public void HeDragsToTheLeafAndTheBin()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(1, Nodes.None);
            stage.Open();

            stage.Drag(stage.PlaceOf(bug), BenchSpot.Leaf);
            Assert.That(stage.InHand, Is.EqualTo("Ant 2, Ant 2"));
            Assert.That(stage.Told, Is.EqualTo("BugGrew 2 | plant_eat"));

            stage.Click(BenchSpot.InBox(5, 5));
            stage.Drag(stage.PlaceOf(other), BenchSpot.Bin);
            Assert.That(stage.Desk.Story.Bugs.Of(1), Is.Empty);
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
        }

        [Test]
        public void FromTheLeafNothingIsDragged()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.PointAt(stage.Leaf);
            stage.Press();
            stage.Move(3);
            stage.PointAt(BenchStage.NOWHERE);
            stage.LetGo();
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
        }

        [Test]
        public void ADragBeginsWhereTheButtonWentDown()
        {
            BoxedBug bug = stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            stage.Open();
            stage.PointAt(BenchStage.NOWHERE);
            stage.Press();
            stage.PointAt(Slot(0, 0));
            stage.Move(2);
            stage.LetGo();
            Assert.That(stage.InHand, Is.EqualTo("none, none"));

            stage.PointAt(Slot(1, 0));
            stage.Press();
            stage.Move(2);
            stage.PointAt(Slot(0, 0));
            stage.Move(2);
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            stage.LetGo();
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(0, 0)), Is.SameAs(bug));
        }

        [Test]
        public void WhoHasPointedAtNothingDragsNoMore()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);
            stage.PointAt(stage.PlaceOf(bug));
            stage.Press();
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"), "put back");
            stage.PointAt(BenchStage.NOWHERE);
            stage.PointAt(stage.PlaceOf(bug));

            stage.Key("ENTER");
            stage.PointAt(BenchStage.NOWHERE);
            stage.LetGo();
            Assert.That(stage.Bench.Carried, Is.SameAs(bug), "the button is still the one of the click");
        }

        [Test]
        public void OtherButtonsDoNothing()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);
            stage.PointAt(Slot(0, 0));
            stage.Press(2);
            stage.Move(3);
            stage.LetGo();

            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
        }

        [Test]
        public void AMoveAfterAnExchangeTakesUpTheNewOne()
        {
            BoxedBug old = stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(0, 0)), bug = stage.Add(1, Nodes.None);
            stage.Open();
            stage.Take(bug);
            stage.PointAt(Slot(0, 0));
            stage.Press();
            Assert.That(stage.Bench.Carried, Is.SameAs(old));

            stage.Move(2);
            Assert.That((stage.Bench.Carried, stage.Bench.Chosen), Is.EqualTo((bug, bug)));
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(0, 0)), Is.Null);
            stage.LetGo();
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(0, 0)), Is.SameAs(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
        }

        [Test]
        public void ADragEndsWithThePage()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(bug));
            stage.Press();
            stage.Move(3);

            stage.Hide();
            stage.Show();
            stage.Move(3);
            stage.LetGo();
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
        }

        [Test]
        public void AButtonThatIsDownAlreadyBeginsNoDrag()
        {
            stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            stage.Open();
            stage.PointAt(Slot(0, 0));
            stage.Hide();
            stage.Press();
            stage.Show();
            stage.Frame();

            stage.Move(2);
            stage.Move(2);
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
        }

        private static BenchSpot Slot(int row, int column) => BenchSpot.On(Seat.InSlot(row, column));
    }
}
