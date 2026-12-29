using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>A scene that is watched again goes on with those that the dialogs chain to it.</summary>
    public sealed class WholeSceneTests
    {
        private const string PLAY = "ui_playscene hall_first";

        private static readonly SeenScene SCENE = new SeenScene(5, "First", "hall_first");

        [Test]
        public void ItsChainIsMadeBeforeItIsPlayed() => Assert.That(
            Watched("wave hall_first", "chainscripts Hall_first hall_second hall_third"),
            Is.EqualTo(new[] { "ui_chainscripts Hall_first hall_second hall_third", PLAY }));

        [TestCase("chainscripts hall_first & hall_second hall_third")]
        [TestCase("chainscripts hall_first, hall_second,hall_third")]
        [TestCase("chainscripts hall_first,hall_second &hall_third")]
        public void SignsBetweenTheNamesAreNoScenes(string line) => Assert.That(
            Watched(line), Is.EqualTo(new[] { "ui_chainscripts hall_first hall_second hall_third", PLAY }));

        [Test]
        public void TheSameChainInTwoPlacesIsOne() => Assert.That(
            Watched("chainscripts hall_first hall_second", "chainscripts hall_first hall_Second"),
            Is.EqualTo(new[] { "ui_chainscripts hall_first hall_second", PLAY }));

        [TestCase("chainscripts hall_first")]
        [TestCase("chainscripts hall_zero hall_first hall_second")]
        [TestCase("chainscripts hall_first hall_second", "chainscripts hall_first hall_third")]
        public void WithoutOneThatIsSureItIsPlayedAlone(params string[] lines) =>
            Assert.That(Watched(lines), Is.EqualTo(new[] { PLAY }));

        [Test]
        public void OnlyFilesThatAreOpenCount()
        {
            using FlowStage stage = Stage("chainscripts hall_first hall_second");
            stage.Choices.PlaysWholeCinematics = true;

            Assert.That(Watch(stage, "yard"), Is.EqualTo(new[] { PLAY }));
        }

        [Test]
        public void ItIsPlayedAloneUnlessThePlayerWantsAll()
        {
            using FlowStage stage = Stage("chainscripts hall_first hall_second");

            Assert.That(Watch(stage, "hall"), Is.EqualTo(new[] { PLAY }));
        }

        private static string[] Watched(params string[] lines)
        {
            using FlowStage stage = Stage(lines);
            stage.Choices.PlaysWholeCinematics = true;
            return Watch(stage, "hall");
        }

        private static FlowStage Stage(params string[] lines)
        {
            var stage = new FlowStage();
            stage.Dialogs.Lines["hall"] = lines;
            return stage;
        }

        private static string[] Watch(FlowStage stage, string open)
        {
            stage.Install("global/anoxsave5");
            stage.Saves.OpenFile = open;
            stage.Flow.Watch(SCENE);
            stage.Travel();
            stage.Console.Run();
            return stage.Console.Others.ToArray();
        }
    }
}
