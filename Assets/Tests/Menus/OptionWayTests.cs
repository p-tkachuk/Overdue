using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Where Tab and the arrow keys lead among the columns.</summary>
    [TestFixture]
    public sealed class OptionWayTests
    {
        private const string LEFT = "LEFTARROW", RIGHT = "RIGHTARROW", UP = "UPARROW", DOWN = "DOWNARROW", TAB = "TAB";

        private OptionStage stage;

        [SetUp]
        public void SetUp() => stage = new OptionStage().Open();

        [TestCase("ConfigureKeyboard ExploreMode InteractiveMode TimeMinders VoiceOversOnly")]
        [TestCase("LowRes GammaCorrection Windowed On")]
        [TestCase("MasterVolume AmbientVolume InterfaceVolume CinematicVolume MusicVolume Off Defaults")]
        public void UpAndDownGoRoundInAColumn(string names)
        {
            string[] ring = names.Split(' ');
            Enter(ring[0]);

            Assert.That(ring.Select(_ => stage.Press(DOWN)), Is.EqualTo(ring.Skip(1).Append(ring[0])));
            Assert.That(ring.Select(_ => stage.Press(UP)), Is.EqualTo(ring.Reverse()));
        }

        [TestCase("ConfigureKeyboard", "out", "MasterVolume", "LowRes", "LowRes")]
        [TestCase("ExploreMode", "out", "InterfaceVolume", "GammaCorrection", "GammaCorrection")]
        [TestCase("InteractiveMode", "out", "InterfaceVolume", "GammaCorrection", "GammaCorrection")]
        [TestCase("TimeMinders", "out", "InterfaceVolume", "Windowed", "Windowed")]
        [TestCase("VoiceOversOnly", "out", "Defaults", "On", "On")]
        [TestCase("LowRes", "ConfigureKeyboard", "ConfigureKeyboard", "MasterVolume", "MasterVolume")]
        [TestCase("GammaCorrection", "ExploreMode", "ExploreMode", "InterfaceVolume", "InterfaceVolume")]
        [TestCase("Windowed", "TimeMinders", "TimeMinders", "MusicVolume", "MusicVolume")]
        [TestCase("On", "VoiceOversOnly", "VoiceOversOnly", "Defaults", "Defaults")]
        [TestCase("MasterVolume", "LowRes", "LowRes", "out", "ConfigureKeyboard")]
        [TestCase("AmbientVolume", "LowRes", "LowRes", "out", "ConfigureKeyboard")]
        [TestCase("InterfaceVolume", "GammaCorrection", "GammaCorrection", "out", "ExploreMode")]
        [TestCase("CinematicVolume", "GammaCorrection", "GammaCorrection", "out", "ExploreMode")]
        [TestCase("MusicVolume", "Windowed", "Windowed", "out", "VoiceOversOnly")]
        [TestCase("Off", "Windowed", "Windowed", "out", "VoiceOversOnly")]
        [TestCase("Defaults", "On", "On", "out", "VoiceOversOnly")]
        public void TheOthersLeadFromColumnToColumn(string from, string before, string left, string next, string right)
        {
            Assert.That(Go(from, TAB, HeldKeys.Shift), Is.EqualTo(before));
            Assert.That(Go(from, LEFT, HeldKeys.None), Is.EqualTo(left));
            Assert.That(Go(from, TAB, HeldKeys.None), Is.EqualTo(next));
            Assert.That(Go(from, RIGHT, HeldKeys.Shift), Is.EqualTo(right), "Shift does nothing with an arrow");
        }

        [Test]
        public void TheColumnIsChosenBeforeTheNextFrame()
        {
            Enter("ExploreMode");

            Assert.That(stage.Page.Press(TAB, HeldKeys.None));

            Assert.That(stage.Seen, Has.Length.EqualTo(4).And.Contains("GammaCorrection"));
            Assert.That(stage.WithKeys, Is.EqualTo("GammaCorrection"));
        }

        [Test]
        public void HeGoesOnFromWhatHadTheKeysLast()
        {
            Enter("Windowed");
            stage.PointAtNothing();

            Assert.That(stage.Press(TAB), Is.EqualTo("MusicVolume"));
        }

        [Test]
        public void FromAControlOfOthersThePageLeadsNowhere()
        {
            Enter("Windowed");
            var other = new PushButton(0, 400) { Text = "other" };
            stage.Board.Add(other);
            stage.Board.WithKeys = other;
            stage.Frame();
            Assert.That(stage.Page.Press(TAB, HeldKeys.None), Is.False);

            stage.Board.WithKeys = null;
            stage.Frame();

            Assert.That(stage.Page.Press(TAB, HeldKeys.None), Is.False, "nor when that one had them last");
        }

        [Test]
        public void OtherKeysAreForOthers()
        {
            Enter("ConfigureKeyboard");

            Assert.That(new[] { "ESCAPE", "ENTER", UP, DOWN, "PGUP", "x" }
                .Where(key => stage.Page.Press(key, HeldKeys.None)), Is.Empty);
        }

        [Test]
        public void OutToTheFrontNoColumnIsChosenAnyMore()
        {
            Enter("ExploreMode");
            stage.Page.Press(TAB, HeldKeys.Shift);
            Assert.That(stage.Seen, Has.Length.EqualTo(5), "not yet");
            stage.Board.WithKeys = null;
            stage.Frame();
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void TheColumnStaysWhenHeCannotGoOutOrGoesOutBehind()
        {
            Enter("ExploreMode");
            stage.Press(TAB, HeldKeys.Shift);
            stage.PointAtNothing();
            Assert.That(stage.Seen, Has.Length.EqualTo(5), "the keys had stayed in it");

            Enter("Defaults");
            stage.Page.Press(TAB, HeldKeys.None);
            stage.PointAtNothing();
            Assert.That(stage.Seen, Has.Length.EqualTo(7));
        }

        [Test]
        public void FromOutsideOneComesToKeysAndToTheFirstVolume()
        {
            Assert.That(stage.Page.First, Is.SameAs(stage.Control("ConfigureKeyboard")));
            Assert.That(stage.Page.Last, Is.SameAs(stage.Control("MasterVolume")));
            Assert.That(stage.Seen, Is.Empty, "asking chooses nothing");

            stage.Board.GoTo(stage.Page.Last);
            stage.Frame();

            Assert.That(stage.Seen, Has.Length.EqualTo(7));
        }

        [Test]
        public void ANewMenuKnowsNothingOfWhoHadTheKeysInTheOneBefore()
        {
            Enter("ExploreMode");
            stage.PointAtNothing();
            Assert.That(stage.Press(TAB), Is.EqualTo("GammaCorrection"), "he goes on from there");

            stage.PointAtNothing();
            stage.Page.Hide();
            stage.Open();

            Assert.That(stage.Press(TAB), Is.EqualTo("out"));
        }

        private string Go(string from, string key, HeldKeys held)
        {
            Enter(from);
            return stage.Press(key, held);
        }

        private void Enter(string name)
        {
            stage.Board.PointedAt = null;
            stage.Board.WithKeys = stage.Control(name);
            stage.Frame();
        }
    }
}
