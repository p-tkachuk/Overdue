using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The nodes and slots of the device, the lines between the nodes, and the foot.</summary>
    public class PaintedSeatTests
    {
        private static readonly Seat NODE = Seat.OnNode(6), SLOT = Seat.InSlot(0, 1), OTHER = Seat.InSlot(0, 0);

        private PaintedStage stage;

        [SetUp]
        public void SetUp() => stage = new PaintedStage();

        [Test]
        public void NodesThenSlotsThenTheFoot()
        {
            stage.Story.Bugs.Petals = 40;
            string[] over = stage.Over;
            string[] places = over.Where(line => line.StartsWith("fs_nipple1 ")).ToArray();
            Assert.That(places, Is.EqualTo(new[]
            {
                "526,108", "549,162", "501,162", "476,108", "501,61", "549,61", "575,108", "510,205", "526,238",
                "542,205",
            }.Select(place => "fs_nipple1 " + place)), "the third row has no open slot");
            Assert.That(over.Skip(over.Length - 2), Is.EqualTo(new[]
            {
                "fs_newbotum 2,395", "anox5 47,282: 40",
            }));
        }

        [Test]
        public void ANodeWithNobody()
        {
            Assert.That(stage.AtSeat(NODE), Is.EqualTo(new[]
            {
                "fs_bug_host_outline 577,108 (3 3 3)", "fs_nipple1 575,108",
                "fs_bug_host_outline 577,108 (255 64 255 alpha 0.10)",
            }));
            stage.Entered = NODE;
            Assert.That(stage.AtSeat(NODE).Last(), Does.EndWith("alpha 0.10)"), "nor when he has come to it");
            stage.Add(3, Nodes.Purple, stage.Device, OTHER);
            Assert.That(stage.AtSeat(NODE).Last(), Is.EqualTo("fs_bug_host_outline 577,108 (255 64 255)"));
            stage.Entered = null;
            Assert.That(stage.AtSeat(NODE).Last(), Does.EndWith("(255 64 255 alpha 0.60)"));
        }

        [Test]
        public void ASlotWithNobody()
        {
            stage.Add(3, Nodes.None, stage.Device, OTHER);
            stage.Watched = OTHER;
            Assert.That(stage.AtSeat(SLOT).Last(), Is.EqualTo("fs_bug_host_outline 544,205 (48 48 48 alpha 0.60)"));
            Assert.That(stage.AtSeat(OTHER)[2], Is.EqualTo("fs_bug_host_outline 512,205 (192 192 192)"), "watched");
            stage.PointedAt = BenchSpot.On(SLOT);
            Assert.That(stage.AtSeat(SLOT).Last(), Is.EqualTo("fs_bug_host_outline 544,205 (48 48 48)"));
            stage.PointedAt = null;
            stage.WithKeys = BenchSpot.On(SLOT);
            Assert.That(stage.AtSeat(SLOT).Skip(2), Is.EqualTo(new[]
            {
                "fs_bug_host_outline 544,205 (48 48 48)", "fs_bug_host_select 541,202",
            }));
        }

        [Test]
        public void ABugOnASeat()
        {
            stage.Moved = new Vector2(1000f, 0f);
            BoxedBug bug = stage.Add(3, Nodes.Purple, stage.Device, NODE);
            const string BUG = "fs_bug_frame2_bw 1575,106";
            Assert.That(stage.AtSeat(NODE).Skip(3), Is.EqualTo(new[]
            {
                BUG + " (3 3 3)", BUG + " (0 192 192 alpha 0.60)",
            }));
            stage.WithKeys = BenchSpot.On(NODE);
            Assert.That(stage.AtSeat(NODE).Skip(4), Is.EqualTo(new[]
            {
                BUG + " (0 192 192)", "fs_bug_host_select 1574,105",
            }));
            stage.IsFaint = true;
            Assert.That(stage.AtSeat(NODE)[4], Is.EqualTo(BUG + " (0 192 192)"), "nobody is chosen");
            stage.Chosen = bug;
            Assert.That(stage.AtSeat(NODE)[4], Is.EqualTo(BUG + " (0 192 192 alpha 0.60)"));
            stage.WithKeys = null;
            Assert.That(stage.AtSeat(NODE).Skip(3), Is.EqualTo(new[]
            {
                BUG + " (3 3 3)", BUG + " (0 192 192 alpha 0.36)",
            }), "what is behind it is never faint");
        }

        [Test]
        public void ItFlashesWhenItIsFilled()
        {
            stage.Add(3, Nodes.None, stage.Device, SLOT);
            stage.Filled = SLOT;
            stage.FilledAt = stage.Now;
            string[] flash = Enumerable.Repeat("fs_bug_frame1 542,203", 3).ToArray();
            Assert.That(stage.AtSeat(SLOT).Skip(5), Is.EqualTo(flash));
            stage.Pass(0.5f);
            Assert.That(stage.AtSeat(SLOT).Skip(5), Is.EqualTo(flash.Select(line => line + " (alpha 0.25)")));
            Assert.That(stage.AtSeat(OTHER), Has.Length.EqualTo(3), "another seat");
            stage.Filled = OTHER;
            Assert.That(stage.AtSeat(OTHER), Has.Length.EqualTo(3), "nobody is there any more");
            stage.Filled = SLOT;
            stage.Pass(0.75f);
            Assert.That(stage.AtSeat(SLOT), Has.Length.EqualTo(5), "the second is over");
        }

        [Test]
        public void LinesOfTheWatchedSlot()
        {
            BugLine[] lines = { new BugLine(11, 6, 1), new BugLine(2, 0, 3), new BugLine(4, 0, 5) };
            stage.Rules.LinesOfAll = lines;
            stage.Add(3, Nodes.None, stage.Device, SLOT);
            Assert.That(Bands(), Is.Empty, "no slot is watched");
            stage.Watched = SLOT;
            string[] bands = Bands();
            Assert.That(bands, Is.EqualTo(new[]
            {
                "band 542,108 (alpha 0.31); 492,108 (0 255 0 alpha 0.31); 492,136 (0 255 0 alpha 0.31); "
                    + "542,136 (alpha 0.31)",
                "band 530,117 (alpha 0.31); 553,70 (64 64 255 alpha 0.31); 578,80 (64 64 255 alpha 0.31); "
                    + "555,127 (alpha 0.31)",
                "band 579,117 (255 64 255 alpha 0.31); 553,171 (255 0 0 alpha 0.31); 578,181 (255 0 0 alpha 0.31); "
                    + "604,127 (255 64 255 alpha 0.31)",
            }));
        }

        // Each frame is so much later than the one before.
        [Test]
        public void TheLinesGetDarkAndBrightInTurns()
        {
            WatchOneLine();
            foreach ((float seconds, string alpha) in new[]
            {
                (0f, "0.31"), (0.5f, "0.23"), (0.5f, "0.03"), (0.25f, "0.03"), (0.5f, "0.11"), (0.75f, "0.31"),
                (0.5f, "0.23"), (5f, "0.03"), (0.5f, "0.11"),
            })
            {
                stage.Pass(seconds);
                Assert.That(Bands().Single(), Does.StartWith($"band 542,108 (alpha {alpha}); "));
            }
        }

        [Test]
        public void TheirFirstTurnBeginsAsTheMenuOpens()
        {
            WatchOneLine();
            stage.Pass(3f);
            Assert.That(Bands().Single(), Does.StartWith("band 542,108 (alpha 0.03); "), "it opened long ago");
            stage.Pass(0.5f);
            Assert.That(Bands().Single(), Does.StartWith("band 542,108 (alpha 0.11); "));
            stage.OpenedAt = stage.Now;
            stage.Pass(0.5f);
            Assert.That(Bands().Single(), Does.StartWith("band 542,108 (alpha 0.23); "), "a new menu");
        }

        private void WatchOneLine()
        {
            stage.Rules.LinesOfAll = new[] { new BugLine(5, 0, 6) };
            stage.Add(3, Nodes.None, stage.Device, SLOT);
            stage.Watched = SLOT;
        }

        // Those of a whole frame.
        private string[] Bands()
        {
            _ = stage.Under;
            return stage.Over.Where(line => line.StartsWith("band ")).ToArray();
        }
    }
}
