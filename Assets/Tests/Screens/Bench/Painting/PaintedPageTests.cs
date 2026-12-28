using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What lies under the controls, whoever is chosen.</summary>
    public class PaintedPageTests
    {
        private const string STATE = "anoxthin in 434,391 size 196,32: ";

        private PaintedStage stage;

        [SetUp]
        public void SetUp() => stage = new PaintedStage();

        [Test]
        public void EverythingInItsOrder()
        {
            const string BAR = "mark {0}, ByValue, {1} in _anoxthin (160 160 160)";
            Assert.That(stage.Under, Is.EqualTo(new[]
            {
                "fs_bug_top 440,5 size 200,200 (alpha 0.90)",
                "fs_bug_bot 440,205 size 200,200 (alpha 0.90)",
                "fill 434,367 size 196,80 (1 1 1)",
                "panel 434,367 size 196,80 CurrentHost",
                "panel 434,368 size 161,16 without title",
                "bar 534,399: 62.5 of 100, before 62.5, " + string.Format(BAR, 62.5, "MysPower"),
                "bar 534,415: 31 of 100, before 31, " + string.Format(BAR, 31, "MysHarmony"),
                "panel 175,160 size 256,288 AvailableBugs",
                "fill 5,270 size 160,130 (1 1 1)",
                "panel 5,270 size 160,130 CurrentBug",
                "_anox10 43,327: NoInfoBugSelected (0 240 255)",
                "fill 175,55 size 256,75 (1 1 1)",
                "panel 175,55 size 256,75 CurrentFunction",
                "_anox10 251,84: NoFunctionBugSelected (0 240 255)",
            }));
        }

        [TestCase(DeviceState.SlotsEmpty, "HostHas0TotalOutputAddSome")]
        [TestCase(DeviceState.SlotIdle, "HostFunctionHas0OutputMakeSure")]
        [TestCase(DeviceState.RowSkipped, "HoleInFunctionPattern")]
        public void ADeviceThatIsNotReadyHasNoBars(DeviceState state, string text)
        {
            stage.Rules.SetState(stage.Device, state);
            string[] under = stage.Under;
            Assert.That(under[5], Is.EqualTo(STATE + text + " (255 0 0)"));
            Assert.That(under[6], Does.StartWith("panel 175,160 "));
        }

        [Test]
        public void TheFrameOfTheFieldIsLitWithTheKeys()
        {
            stage.GiveKeys(new EditField(434, 368));
            Assert.That(stage.Under[4], Is.EqualTo("panel 434,368 size 161,16 without title lit"));
            stage.GiveKeys(new PushButton(613, 368));
            Assert.That(stage.Under[4], Is.EqualTo("panel 434,368 size 161,16 without title"), "another control");
        }

        [Test]
        public void NothingIsWrittenWithoutFonts()
        {
            stage.Words.HasFonts = false;
            stage.Rules.SetState(stage.Device, DeviceState.SlotIdle);
            stage.Watched = Seat.InSlot(0, 0);
            stage.Chosen = stage.Add(2, Stories.Nodes.Red, stage.Device, Seat.InSlot(0, 0));
            string[] all = stage.Under.Concat(stage.Over).ToArray();
            Assert.That(all.Where(line => line.Contains(": ")), Is.Empty);
            Assert.That(all, Does.Contain("fs_bug_node_empty 45,307"), "all else is there");
            Assert.That(all, Does.Contain("fs_newbotum 2,395"));
        }
    }
}
