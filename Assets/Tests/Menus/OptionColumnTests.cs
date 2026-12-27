using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The page as a whole, its three columns, and what their controls look like.</summary>
    [TestFixture]
    public sealed class OptionColumnTests
    {
        private const string GAME = "GameOptions", VIDEO = "VideoOptions", AUDIO = "AudioOptions";

        private static readonly string[] COLUMNS = { GAME, VIDEO, AUDIO };

        private OptionStage stage;

        [SetUp]
        public void SetUp() => stage = new OptionStage();

        [Test]
        public void ItSaysWhatItIsAndCanAlwaysBeOpenedAndLeft()
        {
            stage.Open();

            Assert.That((stage.Page.Name, stage.Page.Help, stage.Page.CanOpen, stage.Page.HidesFoot),
                Is.EqualTo(("Options", "SetGameOptions", true, false)));
            foreach (bool closes in new[] { false, true })
            {
                Assert.That(stage.Page.MayLeave(closes, () => Assert.Fail("goes by itself")));
            }

            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Settings.Written(), Is.Empty);
        }

        [Test]
        public void NothingIsChosenAtFirstAndAllCanBePointedAt()
        {
            stage.Open();

            Assert.That(stage.Seen, Is.Empty);
            Control[] inside = stage.Board.Controls.Where(one => one.Height != 220 && !one.IsHidden).ToArray();
            Assert.That(inside.Length, Is.EqualTo(16));
            Assert.That(inside.All(one => one.IsUnseen && one.IsDim), "what is in the columns can get the keys");
            foreach (string name in COLUMNS)
            {
                Control column = stage.Control(name);
                Assert.That((column.IsHidden, column.IsDim, column.IsUnseen, column.NeverHasKeys),
                    Is.EqualTo((false, false, true, true)), name);
                Assert.That((column.X, column.Y, column.Width),
                    Is.EqualTo((new[] { 208, 351, 494 }[Array.IndexOf(COLUMNS, name)], 30, 120)));
                Assert.That(column.Help, Is.Null);
            }
        }

        [TestCase(GAME, "ConfigureKeyboard ExploreMode InteractiveMode TimeMinders VoiceOversOnly")]
        [TestCase(VIDEO, "LowRes GammaCorrection Windowed On")]
        [TestCase(AUDIO, "MasterVolume AmbientVolume InterfaceVolume CinematicVolume MusicVolume Off Defaults")]
        public void PointingAtAColumnShowsWhatIsInIt(string name, string seen)
        {
            stage.Open();
            stage.PointAt(name == GAME ? VIDEO : GAME);

            stage.PointAt(name);

            Assert.That(stage.Seen.OrderBy(one => one), Is.EqualTo(seen.Split(' ').OrderBy(one => one)));
            Assert.That(stage.Board.Controls.Where(one => !one.IsUnseen).All(one => !one.IsDim));
            Assert.That(COLUMNS.Where(one => stage.Control(one).IsHidden), Is.EqualTo(new[] { name }));
            Assert.That(stage.Taken(), Is.Empty, "without a sound");
        }

        [Test]
        public void AColumnStaysChosenUntilAnotherOneIs()
        {
            stage.Open();
            stage.PointAt(VIDEO);

            stage.PointAtNothing();
            Assert.That(stage.Seen, Has.Length.EqualTo(4));
            stage.Board.WithKeys = stage.Control("Windowed");
            stage.Board.PointedAt = stage.Control(GAME);
            stage.Frame();

            Assert.That(stage.WithKeys, Is.EqualTo("nobody"), "what is in the column before loses the keys");
            Assert.That(stage.Seen, Does.Contain("ExploreMode"));
        }

        [Test]
        public void TheColumnOfWhatHasTheKeysIsChosenWhateverIsPointedAt()
        {
            stage.Open();
            stage.Board.PointedAt = stage.Control(GAME);

            stage.Board.WithKeys = stage.Control("MusicVolume");
            stage.Frame();

            Assert.That(stage.Seen, Does.Contain("MusicVolume"));
            Assert.That(stage.WithKeys, Is.EqualTo("MusicVolume"));
        }

        [Test]
        public void TheControlsOfAColumnLieOverItsButton()
        {
            stage.Open();

            int first = stage.Board.Controls.FindIndex(one => one.Height == 220);

            Assert.That(stage.Board.Controls.FindLastIndex(one => one.Height != 220), Is.LessThan(first));
        }

        [Test]
        public void HidingTakesAllAwayAndShowingBeginsWithoutAColumn()
        {
            stage.Open();
            stage.PointAt(AUDIO);
            stage.Page.Hide();
            Assert.That(stage.Board.Controls, Is.Empty);

            stage.Board.PointedAt = null;
            stage.Page.Show(0);
            stage.Frame();

            Assert.That(stage.Seen, Is.Empty);
        }

        [TestCase(1, "ConfigureKeyboard", 5)]
        [TestCase(2, "Windowed", 4)]
        [TestCase(3, "MasterVolume", 7)]
        public void AnItemChoosesItsColumn(int item, string one, int count)
        {
            stage.Page.Open(stage.Desk);
            stage.Page.Show(item);
            Assert.That(stage.Seen, Has.Length.EqualTo(count).And.Contains(one), "at once");
            stage.Frame();
            Assert.That(stage.Seen, Has.Length.EqualTo(count).And.Contains(one));
            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));

            stage.Page.Hide();
            stage.Page.Show(0);
            stage.Frame();
            Assert.That(stage.Seen, Is.Empty, "it counts once");
        }

        [TestCase("ConfigureKeyboard", 213, 59, 38, true, "_anox10", "ConfiguresKeyboardKeyBindings")]
        [TestCase("ExploreMode", 213, 97, 38, true, "_anox10", "ExploreModeHelp")]
        [TestCase("InteractiveMode", 213, 135, 38, true, "_anox10", "InteractiveModeHelp")]
        [TestCase("TimeMinders", 213, 181, 24, false, "_anox10", "SavePointsHelp")]
        [TestCase("VoiceOversOnly", 213, 216, 38, true, "_standardthin", "SubtitleOptionsHelp")]
        [TestCase("LowRes", 356, 78, 24, true, "_anox10", "ResolutionHelp")]
        [TestCase("Windowed", 356, 164, 24, false, "_anox10", "FullScreenHelp")]
        [TestCase("On", 356, 207, 24, false, "_anox10", "FancyGraphicsHelp")]
        [TestCase("Off", 499, 198, 24, true, "_anox10", "Specify3dAudioOptions")]
        [TestCase("Defaults", 499, 224, 24, true, "_anox10", "LoadDefaultValuesForAudioOptions")]
        public void ButtonsAreWhereTheyBelong(
            string name, int x, int y, int height, bool isWrapped, string font, string help)
        {
            stage.Open();

            PushButton button = stage.Button(name);

            Assert.That((button.X, button.Y, button.Width, button.Height), Is.EqualTo((x, y, 110, height)));
            Assert.That((button.IsWrapped, button.Font, button.Help), Is.EqualTo((isWrapped, font, help)));
            Assert.That(new[] { button.Picture, button.BrightPicture, button.PressedPicture, button.DimPicture }
                .All(one => one == "graphics/interface/fatstat/fs_alphasquare.tga"));
            Assert.That(button.IsStretched && button.HasBack);
        }

        [TestCase("GammaCorrection", 361, 121, "AdjustVideoGammaSetting")]
        [TestCase("MasterVolume", 504, 59, "AdjustMasterSoundVolume")]
        [TestCase("AmbientVolume", 504, 86, "AdjustAmbientSoundEffectsVolume")]
        [TestCase("InterfaceVolume", 504, 113, "AdjustInterfaceSoundVolume")]
        [TestCase("CinematicVolume", 504, 140, "AdjustSpokenDialogVolume")]
        [TestCase("MusicVolume", 504, 167, "AdjustBackgroundMusicVolume")]
        public void SlidersAreWhereTheyBelong(string name, int x, int y, string help)
        {
            stage.Open();

            NumberSlider slider = stage.Slider(name);

            Assert.That((slider.X, slider.Y, slider.Help), Is.EqualTo((x, y, help)));
            Assert.That(slider.Bar.TitleColor, Is.EqualTo(new Vector4(0f, 0f, 0f, 1f)));
        }
    }
}
