using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The current function, which is that of the watched slot.</summary>
    public class PaintedFunctionTests
    {
        private static readonly Seat SLOT = Seat.InSlot(1, 0);

        private PaintedStage stage;

        [SetUp]
        public void SetUp() => stage = new PaintedStage();

        [Test]
        public void ABugInTheWatchedSlot()
        {
            stage.Rules.LinesOfAll = new[] { new BugLine(9, 4, 5), new BugLine(2, 0, 3) };
            stage.Add(4, Nodes.Yellow | Nodes.Blue, stage.Device, SLOT);
            stage.Add(1, Nodes.None, stage.Device, Seat.OnNode(5));
            stage.Add(0, Nodes.None, stage.Device, Seat.OnNode(6));
            stage.Watched = SLOT;
            stage.Chosen = stage.Add(6, Nodes.None);
            stage.IsFaint = true;
            Assert.That(stage.CurrentFunction, Is.EqualTo(new[]
            {
                "fs_bug_in_box 180,60 (64 64 255)",
                "fs_bug_connect_2 180,60 (160 160 160)",
                "fs_bug_connect_9 180,60 (160 160 160)",
                "_anox10 212,57: Kind4 (64 64 255)",
                "fs_bug_node_empty 212,76",
                "fs_bug_node_empty 224,76 (255 255 0)",
                "fs_bug_node_full 236,76 (255 255 0)",
                "fs_bug_node_empty 236,76 (64 64 255)",
                "fs_bug_host_outline 178,58 (192 192 192)",
                "_anox10 255,83: FunctionEffectLabel (0 240 255)",
                "_anox10 353,83: code4 (64 64 255)",
                "_anox10 145,100: FunctionLevelLabel (0 240 255)",
                "_anox10 238,100: 3 (64 64 255)",
                "_anox10 265,100: FunctionCostLabel (0 240 255)",
                "_anox10 353,100: 21 (64 64 255)",
                "_anox10 135,117: FunctionBugCostLabel (0 240 255)",
                "_anox10 238,117: 14 (64 64 255)",
                "_anox10 255,117: FunctionOutputLabel (0 240 255)",
                "_anox10 353,117: 34 (64 64 255)",
            }));
        }

        [Test]
        public void TheFiguresAreThoseOfItsSlot()
        {
            stage.Add(4, Nodes.None, stage.Device, SLOT);
            stage.Watched = SLOT;
            stage.Rules.SetFigures(stage.Device, SLOT, 55, 89);
            string[] function = stage.CurrentFunction;
            Assert.That(function, Does.Contain("_anox10 353,100: 55 (64 64 255)"));
            Assert.That(function, Does.Contain("_anox10 353,117: 89 (64 64 255)"));
        }

        [Test]
        public void WhatAWildOneDoesThereIsNotKnown()
        {
            stage.Add(Bug.WILD, Nodes.None, stage.Device, SLOT);
            stage.Watched = SLOT;
            string[] function = stage.CurrentFunction;
            Assert.That(function, Does.Contain("_anox10 238,100: 7 (40 45 128)"));
            Assert.That(function, Does.Contain("_anox10 353,100: ??? (40 45 128)"));
            Assert.That(function, Does.Contain("_anox10 238,117: 25 (40 45 128)"));
            Assert.That(function, Does.Contain("_anox10 353,117: ??? (40 45 128)"));
        }

        [Test]
        public void ItIsFaintWhenItIsTheChosenOne()
        {
            BoxedBug bug = stage.Add(4, Nodes.None, stage.Device, SLOT);
            stage.Watched = SLOT;
            stage.IsFaint = true;
            stage.Chosen = stage.Add(4, Nodes.Red);
            Assert.That(stage.CurrentFunction.First(), Is.EqualTo("fs_bug_in_box 180,60 (64 64 255)"), "one like it");
            stage.Chosen = bug;
            Assert.That(stage.CurrentFunction.First(), Is.EqualTo("fs_bug_in_box 180,60 (64 64 255 alpha 0.60)"));
        }
    }
}
