using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The current bug, which is the chosen one.</summary>
    public class PaintedBugTests
    {
        private static readonly Seat SLOT = Seat.InSlot(0, 1);

        private PaintedStage stage;

        [SetUp]
        public void SetUp() => stage = new PaintedStage();

        [Test]
        public void AFreeBug()
        {
            stage.Chosen = stage.Add(2, Nodes.Red | Nodes.Cyan);
            stage.Rules.LinesOfAll = new[] { new BugLine(0, 0, 1), new BugLine(11, 6, 1), new BugLine(3, 0, 4) };
            Assert.That(stage.CurrentBug, Is.EqualTo(new[]
            {
                "fs_bug_in_box 13,308 (0 255 0)",
                "fs_bug_connect_0 13,308 (160 160 160)",
                "fs_bug_connect_3 13,308 (160 160 160)",
                "fs_bug_connect_11 13,308 (160 160 160)",
                "fs_bug_in_box_sel 9,304",
                "_anox10 45,305: Kind2 (0 255 0)",
                "fs_bug_node_empty 45,324",
                "fs_bug_node_empty 57,324 (255 0 0)",
                "fs_bug_node_empty 69,324 (0 192 192)",
                "thinbright 100,390: Unassigned",
                "fs_bug_host_outline 10,349 (96 96 96)",
                "fs_bug_in_use 20,345 (0 255 0)",
                "_anox10 22,383: ??? (0 240 255)",
                "_anox10 60,341: BugLevelLabel (0 240 255)",
                "_anox10 128,341: 3 (0 255 0)",
                "_anox10 65,358: BugCostLabel (0 240 255)",
                "_anox10 128,358: 12 (0 255 0)",
                "_anox10 55,375: BugOutputLabel (0 240 255)",
                "_anox10 128,375: ??? (0 255 0)",
            }));
        }

        [Test]
        public void TheNodeOnWhichItSits()
        {
            stage.Chosen = stage.Add(3, Nodes.None, stage.Device, Seat.OnNode(5));
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("thinbright 112,390: The Harp"));
            Assert.That(bug, Does.Contain("fs_bug_host_outline 10,349 (64 64 255)"));
            Assert.That(bug, Does.Contain("_anox10 17,383: +225% (0 240 255)"));
            Assert.That(bug.Last(), Is.EqualTo("_anox10 128,375: 63 (0 192 192)"));
        }

        [Test]
        public void TheNodeToWhichHeHasComeCountsBeforeItsOwn()
        {
            stage.Chosen = stage.Add(3, Nodes.None, stage.Device, Seat.OnNode(5));
            stage.Entered = Seat.OnNode(2);
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("fs_bug_host_outline 10,349 (255 255 0)"));
            Assert.That(bug, Does.Contain("_anox10 17,383: +150% (0 240 255)"));
            Assert.That(bug.Last(), Is.EqualTo("_anox10 128,375: 33 (0 192 192)"));
        }

        [TestCase(Seating.NotCovered)]
        [TestCase(Seating.Opposed)]
        public void ANodeThatDoesNotTakeIt(Seating why)
        {
            stage.Chosen = stage.Add(3, Nodes.None);
            stage.Entered = Seat.OnNode(1);
            stage.Rules.Refused[Seat.OnNode(1)] = why;
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("fs_bug_host_outline 10,349 (255 0 0)"));
            Assert.That(bug, Does.Contain("_anox10 22,383: XXX (0 240 255)"));
            Assert.That(bug.Last(), Is.EqualTo("_anox10 128,375: 0 (0 192 192)"));
        }

        [Test]
        public void ItSitsInASlotWhereverHePoints()
        {
            stage.Chosen = stage.Add(7, Nodes.None, stage.Device, SLOT);
            stage.Entered = Seat.OnNode(2);
            Assert.That(stage.CurrentBug.Skip(5), Is.EqualTo(new[]
            {
                "fs_bug_host_outline 10,364 (48 48 48)",
                "fs_bug_in_use 20,360 (80 80 80)",
                "_anox10 10,342: CreateFunction (0 240 255)",
                "_anox10 55,369: code7 (80 80 80)",
            }));
        }

        [Test]
        public void ItSitsInASlotOfAnotherDevice()
        {
            stage.Chosen = stage.Add(7, Nodes.None, stage.Lute, Seat.InSlot(0, 0));
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("thinbright 112,390: The Lute"));
            Assert.That(bug.Last(), Is.EqualTo("_anox10 55,369: code7 (80 80 80)"));
            stage.Entered = Seat.OnNode(2);
            Assert.That(stage.CurrentBug, Is.EqualTo(bug), "he has come to a node");
        }

        [Test]
        public void ANodeOfAnotherDeviceSaysNothing()
        {
            stage.Chosen = stage.Add(7, Nodes.None, stage.Lute, Seat.OnNode(4));
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("thinbright 112,390: The Lute"));
            Assert.That(bug, Does.Contain("fs_bug_host_outline 10,349 (96 96 96)"));
            Assert.That(bug, Does.Contain("_anox10 22,383: ??? (0 240 255)"));
        }

        // Two bugs of a kind are told apart by their nodes.
        [Test]
        public void WhereOneLikeItSitsSaysNothing()
        {
            stage.Add(3, Nodes.Blue, stage.Device, SLOT);
            stage.Add(3, Nodes.Cyan, stage.Device, Seat.OnNode(1));
            stage.Chosen = stage.Add(3, Nodes.None, stage.Device, Seat.OnNode(2));
            Assert.That(stage.CurrentBug, Does.Contain("fs_bug_host_outline 10,349 (255 255 0)"), "on another node");
            stage.Chosen = stage.Add(3, Nodes.Red);
            Assert.That(stage.CurrentBug, Does.Contain("fs_bug_host_outline 10,349 (96 96 96)"), "a free one");
        }

        [Test]
        public void HeHasComeToASlot()
        {
            stage.Chosen = stage.Add(5, Nodes.None, stage.Device, Seat.OnNode(4));
            stage.Entered = SLOT;
            Assert.That(stage.CurrentBug.Last(), Is.EqualTo("_anox10 55,369: code5 (255 64 255)"));
        }

        [Test]
        public void AWildOneIsNotKnown()
        {
            stage.Chosen = stage.Add(Bug.WILD, Nodes.None);
            stage.Entered = Seat.OnNode(4);
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("_anox10 45,305: Kind15 (40 45 128)"));
            Assert.That(bug.Count(line => line.StartsWith("fs_bug_node_empty ")), Is.EqualTo(7));
            Assert.That(bug, Does.Contain("fs_bug_node_empty 117,324 (255 64 255)"));
            Assert.That(bug, Does.Contain("fs_bug_host_outline 10,349 (0 192 192)"));
            Assert.That(bug, Does.Contain("_anox10 22,383: ??? (0 240 255)"));
            Assert.That(
                bug.Where(line => line.Contains(" 128,")), Is.EqualTo(new[] { 341, 358, 375 }
                    .Select(top => $"_anox10 128,{top}: ??? (40 45 128)")));
        }

        [Test]
        public void OnlyTheHeadingCanBeFaint()
        {
            stage.Rules.LinesOfAll = new[] { new BugLine(6, 1, 2) };
            stage.Chosen = stage.Add(0, Nodes.None);
            stage.IsFaint = true;
            string[] bug = stage.CurrentBug;
            Assert.That(bug, Does.Contain("_anox10 45,305: Kind0 (255 0 0)"), "its name");
            Assert.That(bug.Where(line => line.StartsWith("fs_")), Is.EqualTo(new[]
            {
                "fs_bug_in_box 13,308 (255 0 0 alpha 0.60)",
                "fs_bug_connect_6 13,308 (160 160 160)",
                "fs_bug_in_box_sel 9,304 (alpha 0.60)",
                "fs_bug_node_empty 45,324",
                "fs_bug_host_outline 10,349 (96 96 96)",
                "fs_bug_in_use 20,345 (255 0 0)",
            }));
        }
    }
}
