using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The bug that he carries.</summary>
    public class PaintedHandTests
    {
        // Of a 64th of a second, in thousandths.
        private const float FRAME = 15.625f;

        private static readonly Seat NODE = Seat.OnNode(1);

        private PaintedStage stage;

        [SetUp]
        public void SetUp() => stage = new PaintedStage();

        [Test]
        public void NothingWithoutOne()
        {
            stage.Chosen = stage.Add(2, Nodes.None);
            Assert.That(stage.InHand, Is.Empty);
        }

        [TestCase(430.9f, 367.9f, true)]
        [TestCase(431f, 367.9f, false)]
        [TestCase(600f, 368f, true)]
        public void AnIconOrTheHand(float x, float y, bool isIcon)
        {
            Carry(2, Nodes.None);
            stage.IsFaint = true;
            stage.PointAt(x, y);
            _ = stage.Under;
            string place = $"{(int)x - 12},{(int)y - 12}";
            Assert.That(stage.InHand, Is.EqualTo(isIcon
                ? new[] { $"fs_bug_in_use {place} (1 1 1)", $"fs_bug_in_use {place} (0 255 0 alpha 0.40)" }
                : new[] { $"fs_bug_frame2 {place} (3 3 3)", $"fs_bug_frame2 {place} (alpha 0.50)" }));
        }

        [Test]
        public void ItIsSeenBesideTheScreenAndTheBenchIsNot()
        {
            _ = stage.Over;
            Assert.That(stage.CountFree(), Is.Zero);
            Carry(2, Nodes.None);
            stage.PointAt(-40f, 100f);
            Assert.That(stage.CountFree(), Is.EqualTo(stage.InHand.Length));
        }

        [Test]
        public void OverTheBoxABandLeadsHome()
        {
            stage.Add(2, Nodes.None);
            Carry(2, Nodes.Red);
            stage.PointAt(313.5f, 342.5f);
            stage.PointedAt = BenchSpot.InBox(5, 4);
            const string GREEN = "(0 255 0 alpha 0.31)";
            Assert.That(stage.InHand, Is.EqualTo(new[]
            {
                "fs_bug_in_use 301,330 (1 1 1)",
                $"band 225,239 {GREEN}; 315,341 {GREEN}; 312,343 {GREEN}; 222,241 {GREEN}",
                "fs_bug_in_use 301,330 (0 255 0)",
            }));
        }

        [Test]
        public void NoBandStraightDownOrToASeat()
        {
            Carry(2, Nodes.None);
            stage.PointAt(191f, 400f);
            stage.PointedAt = BenchSpot.InBox(7, 0);
            Assert.That(stage.InHand, Has.Length.EqualTo(2), "straight down");
            stage.PointAt(250f, 400f);
            Assert.That(stage.InHand, Has.Length.EqualTo(3));
            stage.Entered = NODE;
            Assert.That(stage.InHand, Has.Length.EqualTo(2), "a seat is entered");
        }

        [Test]
        public void HeCanDropItOnTheSeatToWhichHeHasCome()
        {
            Carry(2, Nodes.None);
            stage.PointAt(560f, 170f);
            stage.Entered = NODE;
            Assert.That(CanDrop(), Is.True);
            stage.Entered = Seat.InSlot(0, 0);
            Assert.That(CanDrop(), Is.True, "a slot");
            stage.Rules.Refused[NODE] = Seating.Opposed;
            stage.Entered = NODE;
            Assert.That(CanDrop(), Is.False, "it is refused");
            stage.PointedAt = BenchSpot.Bin;
            Assert.That(CanDrop(), Is.False, "wherever he points");
            stage.Rules.Refused[Seat.InSlot(0, 0)] = Seating.Closed;
            stage.Entered = Seat.InSlot(0, 0);
            Assert.That(CanDrop(), Is.False, "a slot that is refused");
        }

        [Test]
        public void LeafAndBin()
        {
            stage.Story.Bugs.Petals = 1;
            Carry(2, Nodes.All & ~Nodes.Red);
            stage.PointedAt = BenchSpot.Leaf;
            Assert.That(CanDrop(), Is.True, "the leaf");
            stage.Story.Bugs.Petals = 0;
            Assert.That(CanDrop(), Is.False, "without petals");
            stage.Story.Bugs.Petals = 1;
            Carry(3, Nodes.All);
            Assert.That(CanDrop(), Is.False, "the leaf with a full one");
            stage.PointedAt = BenchSpot.Bin;
            Assert.That(CanDrop(), Is.True, "the bin");
            Carry(Bug.WILD, Nodes.None);
            Assert.That(CanDrop(), Is.False, "the bin with a wild one");
            stage.PointedAt = BenchSpot.Leaf;
            Assert.That(CanDrop(), Is.False, "the leaf with a wild one");
        }

        // Each change takes the next of the numbers that chance gives.
        [Test]
        public void TheHandChangesByChance()
        {
            Carry(2, Nodes.None);
            stage.PointAt(500f, 100f);
            var dice = new Dice(PaintedStage.SEED);
            var expected = new List<string>();
            var seen = new List<string>();
            float left = 0f;
            int hand = 1;
            for (int frame = 0; frame < 100; frame++)
            {
                left -= FRAME;
                if (left <= 0)
                {
                    hand = 3 - hand;
                    left = (int)(dice.Share() * 150f + 30f);
                }

                expected.Add("fs_bug_frame" + hand);
                stage.Pass(FRAME / 1000f);
                _ = stage.Under;
                seen.Add(stage.InHand[0].Split(' ')[0]);
            }

            Assert.That(seen, Is.EqualTo(expected));
            stage.Pass(1f);
            Assert.That(stage.InHand[0], Does.StartWith("fs_bug_frame" + hand + " "), "it changes under the controls");
        }

        private void Carry(int kind, Nodes nodes) => stage.Carried = stage.Chosen = stage.Add(kind, nodes);

        private bool CanDrop()
        {
            string last = stage.InHand.Last();
            Assert.That(last, Does.Contain("fs_bug_in_use").Or.Contain("fs_bug_frame"));
            return !last.Contains("alpha");
        }
    }
}
