using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The bugs in the box.</summary>
    public class PaintedBoxTests
    {
        private const string BLACK = "fs_bug_in_box 179,196 (1 1 1)";
        private const string SELECTED = "fs_bug_in_box_sel 175,192";

        private PaintedStage stage;

        [SetUp]
        public void SetUp() => stage = new PaintedStage();

        [Test]
        public void AFreeBugHasItsLines()
        {
            stage.Rules.LinesOfAll = new[] { new BugLine(8, 3, 4), new BugLine(5, 0, 6) };
            stage.Add(1, Nodes.None);
            Assert.That(stage.InBox, Is.EqualTo(new[]
            {
                BLACK, "fs_bug_in_box 179,196 (255 255 0 alpha 0.85)", "fs_bug_connect_5 179,196 (160 160 160)",
                "fs_bug_connect_8 179,196 (160 160 160)",
            }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OneInUseHasNone(bool isCarried)
        {
            stage.Rules.LinesOfAll = new[] { new BugLine(8, 3, 4) };
            BoxedBug bug = isCarried ? stage.Add(1, Nodes.None)
                : stage.Add(1, Nodes.None, stage.Lute, Seat.OnNode(0));
            stage.Carried = isCarried ? bug : null;
            Assert.That(stage.InBox, Is.EqualTo(new[] { BLACK, "fs_bug_in_use 179,196 (255 255 0 alpha 0.40)" }));
        }

        [Test]
        public void OneWhoseDeviceIsGoneIsFree()
        {
            stage.Add(1, Nodes.None).Device = 9;
            Assert.That(stage.InBox, Is.EqualTo(new[] { BLACK, "fs_bug_in_box 179,196 (255 255 0 alpha 0.85)" }));
        }

        [Test]
        public void ItIsBrightWhereHePoints()
        {
            stage.Add(1, Nodes.None);
            stage.PointedAt = BenchSpot.InBox(1, 0);
            Assert.That(stage.InBox, Is.EqualTo(new[] { BLACK, "fs_bug_in_box 179,196 (255 255 0)" }));
            stage.PointedAt = BenchSpot.InBox(1, 1);
            Assert.That(stage.InBox.Last(), Does.EndWith("alpha 0.85)"), "another place");
        }

        [Test]
        public void ItHasAFrameWithTheKeysAndWhenChosen()
        {
            BoxedBug bug = stage.Add(1, Nodes.None, stage.Lute, Seat.OnNode(0));
            string[] bright = { BLACK, "fs_bug_in_use 179,196 (255 255 0)", SELECTED };
            stage.WithKeys = BenchSpot.InBox(1, 0);
            Assert.That(stage.InBox, Is.EqualTo(bright), "with the keys");
            stage.WithKeys = null;
            stage.Chosen = bug;
            Assert.That(stage.InBox, Is.EqualTo(bright), "chosen");
        }

        [Test]
        public void OnlyTheChosenOneIsFaint()
        {
            stage.Chosen = stage.Add(1, Nodes.None);
            stage.Add(2, Nodes.None);
            stage.WithKeys = BenchSpot.InBox(2, 0);
            stage.IsFaint = true;
            Assert.That(stage.InBox, Is.EqualTo(new[]
            {
                BLACK, "fs_bug_in_box 179,196 (255 255 0 alpha 0.60)", SELECTED + " (alpha 0.60)",
                "fs_bug_in_box 179,228 (1 1 1)", "fs_bug_in_box 179,228 (0 255 0)", "fs_bug_in_box_sel 175,224",
            }));
        }

        [Test]
        public void ColumnByColumn()
        {
            stage.Moved = new Vector2(1000f, 0f);
            foreach (int kind in new[] { 0, 0, 7, 9, Bug.WILD, Bug.WILD })
            {
                stage.Add(kind, stage.Story.Bugs.Of(kind).Count == 0 ? Nodes.None : Nodes.Red);
            }

            Assert.That(stage.InBox.Where(line => !line.Contains("(1 1 1)")), Is.EqualTo(new[]
            {
                "fs_bug_in_box 1179,164 (255 0 0 alpha 0.85)", "fs_bug_in_box 1179,388 (80 80 80 alpha 0.85)",
                "fs_bug_in_box 1179,420 (40 45 128 alpha 0.85)", "fs_bug_in_box 1211,164 (255 0 0 alpha 0.85)",
                "fs_bug_in_box 1211,420 (40 45 128 alpha 0.85)",
            }));
        }

        [Test]
        public void EightOfAKind()
        {
            for (int number = 0; number < BugBox.PLACES; number++)
            {
                stage.Add(6, (Nodes)number);
            }

            Assert.That(stage.InBox.Where(line => !line.Contains("(1 1 1)")), Is.EqualTo(
                Enumerable.Range(0, 8).Select(at => $"fs_bug_in_box {179 + 32 * at},356 (192 192 192 alpha 0.85)")));
        }
    }
}
