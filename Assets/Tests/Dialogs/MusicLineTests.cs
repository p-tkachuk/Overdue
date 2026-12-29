using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Our mend of the lines that ask for a level's music, which is off until it is turned on.</summary>
    public sealed class MusicLineTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [TestCase(true, "playlevelmusic mp3/town/night.mp3")]
        [TestCase(false, "playlevelmusic/mp3/town/night.mp3")]
        public void ASlashBehindTheNameIsABlank(bool isOn, string expected)
        {
            stage.Choices.MendsSceneMusic = isOn;
            stage.Level.Switch("1:1", Command.If("night", Command.Line("playlevelmusic/mp3/town/night.mp3")));
            Assert.That(TakenAt(1), Is.EqualTo(new[] { expected }));
        }

        [TestCase(true, 1, "playlevelmusic day.mp3; pauselevelmusic; playscene arrival")]
        [TestCase(true, 0, "playlevelmusic day.mp3")]
        [TestCase(false, 1, "pauselevelmusic; playscene arrival")]
        public void TheTrackOfTheLevelBeginsBeforeItIsPausedForAScene(bool isOn, int night, string expected)
        {
            stage.Choices.MendsSceneMusic = isOn;
            stage.Level.Switch(
                "1:1", Command.If("night", Command.Line("pauselevelmusic"), Command.Line("playscene arrival"))
                    .Else(Command.Line("playlevelmusic day.mp3")));
            Assert.That(string.Join("; ", TakenAt(night)), Is.EqualTo(expected));
        }

        [Test]
        public void ATrackOfItsOwnStays()
        {
            stage.Choices.MendsSceneMusic = true;
            stage.Level.Switch(
                "1:1", Command.If("night", Command.Line("playlevelmusic night.mp3"), Command.Line("pauselevelmusic"))
                    .Else(Command.Line("playlevelmusic day.mp3")));
            Assert.That(TakenAt(1), Is.EqualTo(new[] { "playlevelmusic night.mp3", "pauselevelmusic" }));
        }

        private string[] TakenAt(int night)
        {
            stage.Enter();
            stage.Run.Set("night", night);
            stage.Do("1:1");
            return stage.Taken().ToArray();
        }
    }
}
