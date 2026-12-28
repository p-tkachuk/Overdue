using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the line of help says of the places of the bench.</summary>
    [TestFixture]
    public sealed class BenchHelpTests
    {
        private const string SELECT = "SelectBugHelp";

        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void WithNothingInHand()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            BoxedBug onNode = stage.Add(2, Nodes.None, stage.Big, Seat.OnNode(0));
            stage.Open();

            Assert.That(stage.Leaf.Help, Is.EqualTo("FeedBugsHere"));
            Assert.That(stage.Bin.Help, Is.EqualTo("PlaceBugsHereToReleaseThem"));
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo(SELECT));
            Assert.That(stage.HelpAt(BenchSpot.InBox(7, 7)), Is.EqualTo(SELECT), "also where no bug is");
            Assert.That(stage.HelpAt(Node(0)), Is.EqualTo(SELECT));
            Assert.That(stage.HelpAt(Node(1)), Is.Null);
            Assert.That(stage.HelpAt(Slot(0, 0)), Is.EqualTo(SELECT));
            Assert.That(stage.HelpAt(Slot(1, 0)), Is.Null);

            stage.PointAt(stage.PlaceOf(bug));
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo("SelectAgainToPickUp(Ant)"));
            Assert.That(stage.HelpAt(BenchSpot.InBox(0, 1)), Is.EqualTo(SELECT));
            stage.PointAt(Node(0));
            Assert.That(stage.HelpAt(Node(0)), Is.EqualTo("SelectAgainToPickUp(Cicada)"));
            Assert.That(stage.HelpAt(stage.PlaceOf(onNode)), Is.EqualTo("SelectAgainToPickUp(Cicada)"),
                "in the box too");
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo(SELECT));
            stage.PointAt(Slot(0, 0));
            stage.Press();
            Assert.That(stage.HelpAt(Slot(0, 0)), Is.EqualTo("SelectAgainToPickUp(Bee)"));
        }

        [Test]
        public void WithABugInHand()
        {
            stage.Add(0, Nodes.Red, stage.Big, Seat.InSlot(0, 0));
            stage.Add(1, Nodes.None, stage.Big, Seat.OnNode(0));
            BoxedBug bug = stage.Add(4, Nodes.None);
            stage.Open();
            stage.Take(bug);

            Assert.That(stage.Leaf.Help, Is.EqualTo("FeedThisALifeflowerPetal(Earwig)"));
            Assert.That(stage.Bin.Help, Is.EqualTo("ReleaseThis(Earwig)"));
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo("PutThisBackInTheBox(Earwig)"));
            Assert.That(stage.HelpAt(BenchSpot.InBox(1, 0)), Is.EqualTo("PutThisBackInTheBox(Earwig)"));
            Assert.That(Enumerable.Range(0, 3).Select(node => stage.HelpAt(Node(node))), Is.EqualTo(new[]
            {
                "PlaceThisOnThisInfoNode(Earwig)", "CantPlaceOpposite(Earwig, Bee)", "CantPlaceNode(Earwig)",
            }));
            Assert.That(stage.HelpAt(Slot(0, 0)), Is.EqualTo("PlaceOnFunctionNode(Earwig)"));
            Assert.That(stage.HelpAt(Slot(2, 2)), Is.EqualTo("PlaceOnFunctionNode(Earwig)"));
        }

        [Test]
        public void ItGoesAlongWithWhatHeDoes()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(BenchSpot.InBox(0, 1));
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo(SELECT));
            stage.Key("LEFTARROW");
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo("SelectAgainToPickUp(Ant)"));
            stage.Key("ENTER");
            Assert.That(stage.HelpAt(stage.PlaceOf(bug)), Is.EqualTo("PutThisBackInTheBox(Ant)"));

            stage.Click(Slot(0, 0));
            Assert.That(stage.HelpAt(Slot(0, 0)), Is.EqualTo(SELECT));
            stage.Click(stage.NextArrow);
            Assert.That(stage.HelpAt(Slot(0, 0)), Is.Null, "another device");
        }

        private static BenchSpot Node(int node) => BenchSpot.On(Seat.OnNode(node));

        private static BenchSpot Slot(int row, int column) => BenchSpot.On(Seat.InSlot(row, column));
    }
}
