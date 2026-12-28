using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the page tells the one that paints it.</summary>
    [TestFixture]
    public sealed class BenchSeenTests
    {
        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void ThePainterIsAskedUnderAndOver()
        {
            stage.Open();
            List<Cutout> under = new List<Cutout>(), over = new List<Cutout>();
            stage.Painted.Clear();

            stage.Page.PaintUnder(under);
            Assert.That(stage.PaintedTo, Is.SameAs(under));
            stage.Page.PaintOver(over);
            Assert.That(stage.PaintedTo, Is.SameAs(over));
            Assert.That(stage.Painted, Is.EqualTo(new[] { "under", "over" }));
            Assert.That(stage.Bench.Story, Is.SameAs(stage.Desk.Story));
            Assert.That(stage.Machine.Heard(), Is.Empty);
        }

        [Test]
        public void TheChosenBugBlinksByRealTime()
        {
            stage.Open();
            stage.Frame(0.25f);
            Assert.That(stage.Bench.IsFaint, Is.False);
            stage.Frame(0.25f);
            Assert.That(stage.Bench.IsFaint, Is.True, "half a second with the frame of opening");
            stage.Frame(0.25f);
            stage.Frame(0.234375f);
            Assert.That(stage.Bench.IsFaint, Is.True);
            stage.Frame(BenchStage.FRAME);
            Assert.That(stage.Bench.IsFaint, Is.False);
            stage.Frame(0.75f);
            Assert.That(stage.Bench.IsFaint, Is.True);
            stage.Frame(0.4375f);
            Assert.That(stage.Bench.IsFaint, Is.True, "what is beyond the half second is lost");
        }

        [Test]
        public void ItBlinksOnlyWhileThePageIsShown()
        {
            stage.Open();
            stage.Frame(0.40625f);

            stage.Hide();
            stage.Pass(5f);
            stage.Show();
            stage.Frame(BenchStage.FRAME);
            Assert.That(stage.Bench.IsFaint, Is.False);
            stage.Frame(0.0625f);
            Assert.That(stage.Bench.IsFaint, Is.True, "it goes on where it was");
        }

        [Test]
        public void TimesAreThoseThatReallyPass()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Page.Open(stage.Desk);
            double opened = stage.Now;
            stage.Show();
            Assert.That(stage.Bench.OpenedAt, Is.EqualTo(opened).Within(1e-6));
            Assert.That(stage.Bench.Filled, Is.Null);

            stage.Frame(3f);
            stage.Take(bug);
            stage.PointAt(Slot(0, 0));
            stage.Press();
            double filled = stage.Now;
            stage.Frame(1f);
            Assert.That(stage.Bench.FilledAt, Is.EqualTo(filled).Within(1e-6));
            Assert.That(stage.Bench.OpenedAt, Is.EqualTo(opened).Within(1e-6));

            stage.Hide();
            stage.Pass(1f);
            stage.Show();
            Assert.That(stage.Bench.OpenedAt, Is.EqualTo(opened).Within(1e-6));
            Assert.That(stage.Bench.Filled, Is.EqualTo(Seat.InSlot(0, 0)));
        }

        [Test]
        public void ItTellsWhatHePointsAt()
        {
            stage.Open();
            Assert.That((stage.Bench.PointedAt, stage.Bench.WithKeys, stage.Bench.Entered),
                Is.EqualTo(((BenchSpot?)null, (BenchSpot?)null, (Seat?)null)));

            stage.PointAt(BenchSpot.InBox(Bug.WILD, 7));
            Assert.That(stage.Bench.PointedAt, Is.EqualTo(BenchSpot.InBox(Bug.WILD, 7)));
            Assert.That(stage.Bench.WithKeys, Is.EqualTo(BenchSpot.InBox(Bug.WILD, 7)));
            Assert.That(stage.Bench.Entered, Is.Null);

            stage.PointAt(Slot(2, 1));
            Assert.That(stage.Bench.PointedAt, Is.EqualTo(Slot(2, 1)));
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.InSlot(2, 1)));
            stage.PointAt(BenchSpot.On(Seat.OnNode(3)));
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.OnNode(3)));

            stage.PointAt(stage.Field);
            Assert.That((stage.Bench.PointedAt, stage.Bench.WithKeys, stage.Bench.Entered),
                Is.EqualTo(((BenchSpot?)null, (BenchSpot?)null, (Seat?)null)));
        }

        [Test]
        public void ASeatIsEnteredWithABugInHandToo()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.PointAt(Slot(2, 1));
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.InSlot(2, 1)));
            stage.PointAt(BenchSpot.On(Seat.OnNode(3)));
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.OnNode(3)));
            stage.PointAt(BenchStage.NOWHERE);
            Assert.That(stage.Bench.Entered, Is.Null);
            Assert.That(stage.Bench.Carried, Is.SameAs(bug));
        }

        [Test]
        public void TheLeafAndTheBinAreTold()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.PointAt(stage.Leaf);
            Assert.That(stage.Bench.PointedAt, Is.Null, "it is dim");

            stage.Take(bug);
            stage.PointAt(stage.Leaf);
            Assert.That(stage.Bench.PointedAt, Is.EqualTo(BenchSpot.Leaf));
            stage.PointAt(stage.Bin);
            Assert.That(stage.Bench.PointedAt, Is.EqualTo(BenchSpot.Bin));
            Assert.That(stage.Bench.CornerOf(BenchSpot.Bin).X, Is.EqualTo(5f));
            Assert.That(stage.Bench.CornerOf(BenchSpot.Leaf).X, Is.EqualTo(37f));
        }

        [Test]
        public void ASeatStaysEnteredWhenHeLeavesByAKey()
        {
            stage.Open();
            stage.PointAt(Slot(0, 0));

            stage.Hide();
            stage.PointAt(BenchStage.NOWHERE);
            stage.Show();
            stage.Frame();
            Assert.That(stage.Bench.PointedAt, Is.Null);
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.InSlot(0, 0)));

            stage.PointAt(BenchSpot.InBox(0, 0));
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.InSlot(0, 0)), "he has not gone from it");
            stage.PointAt(BenchSpot.On(Seat.OnNode(1)));
            Assert.That(stage.Bench.Entered, Is.EqualTo(Seat.OnNode(1)));
            stage.PointAt(BenchSpot.InBox(0, 0));
            Assert.That(stage.Bench.Entered, Is.Null);
        }

        private static BenchSpot Slot(int row, int column) => BenchSpot.On(Seat.InSlot(row, column));
    }
}
