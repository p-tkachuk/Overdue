using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What the buttons and sliders in the columns show, change and say.</summary>
    [TestFixture]
    public sealed class OptionChoiceTests
    {
        private const string GAME = "GameOptions", VIDEO = "VideoOptions", AUDIO = "AudioOptions";
        private const string OKAY = "sound okay.wav";

        private OptionStage stage;

        [SetUp]
        public void SetUp() => stage = new OptionStage();

        [TestCase(0f, "TimeMinders", 1f, "Anywhere")]
        [TestCase(0.5f, "TimeMinders", 1f, "Anywhere")]
        [TestCase(1f, "Anywhere", 0f, "TimeMinders")]
        [TestCase(2f, "Anywhere", 0f, "TimeMinders")]
        public void SavePointsGoToAndFro(float number, string text, float next, string then) =>
            Choose(GAME, "u_savealways", number, text, then, $"savealways {next}; u_savealways {next}", OKAY);

        [TestCase(0f, "VoiceOversOnly", 1, "SubtitlesOnly")]
        [TestCase(1.8f, "SubtitlesOnly", 2, "SubtitlesAndVoiceOvers")]
        [TestCase(2f, "SubtitlesAndVoiceOvers", 0, "VoiceOversOnly")]
        [TestCase(3f, "SubtitlesAndVoiceOvers", 0, "VoiceOversOnly")]
        [TestCase(-1f, "SubtitlesAndVoiceOvers", 0, "VoiceOversOnly")]
        public void SubtitlesGoRound(float number, string text, int next, string then) =>
            Choose(GAME, "u_subtitles", number, text, then, $"subtitles {next}; u_subtitles {next}", OKAY);

        [TestCase(3f, "LowRes", 8, "HiRes", "HighResolutionSelected")]
        [TestCase(8f, "HiRes", 3, "LowRes", "LowResolutionSelected")]
        [TestCase(5f, "Custom", 3, "LowRes", "LowResolutionSelected")]
        public void ResolutionWaitsForTheMenuToClose(float number, string text, int next, string then, string said) =>
            Choose(VIDEO, "u_gl_mode", number, text, then, $"u_gl_mode {next}",
                $"{OKAY}; say {said}AppliedAfterExitingTheMenu for 2");

        [TestCase(0f, "Windowed", 1, "FullScreen", "FullScreenModeSelected")]
        [TestCase(1f, "FullScreen", 0, "Windowed", "WindowedModeSelected")]
        public void TheWindowWaitsForTheMenuToClose(float number, string text, int next, string then, string said) =>
            Choose(VIDEO, "u_vid_fullscreen", number, text, then, $"u_vid_fullscreen {next}",
                $"{OKAY}; say {said}AppliedAfterExitingTheMenu for 2");

        [Test]
        public void WhatIsInUseAgainDoesNotWait()
        {
            stage.Settings.PutOnly("u_gl_mode", 8f);
            stage.Settings.PutOnly("u_vid_fullscreen", 1f);
            stage.Open();
            stage.PointAt(VIDEO);

            stage.Click("HiRes");
            stage.Click("FullScreen");

            Assert.That(stage.Asked.Where(one => one.StartsWith("say")), Is.EqualTo(new[]
            {
                "say LowResolutionSelected for 2", "say WindowedModeSelected for 2",
            }));
        }

        [TestCase(1f, "On", 0, "Off")]
        [TestCase(0f, "Off", 1, "On")]
        public void FancyPicturesAreInUseAtOnceAndLieBehindTheTen(float number, string text, int next, string then)
        {
            Choose(VIDEO, "u_usefancy2dgraphics", number, text, then,
                $"u_usefancy2dgraphics {next}; usefancy2dgraphics {next}", OKAY);

            Assert.That(Backs(), Is.EqualTo((next == 1 ? 10 : 0, 10)));
        }

        [Test]
        public void ButtonsBeginWithoutABackWhenNothingIsFancy()
        {
            stage.Settings.PutOnly("u_usefancy2dgraphics", 0f);
            stage.Settings.PutOnly("usefancy2dgraphics", 1f);

            stage.Open();

            Assert.That(Backs(), Is.EqualTo((0, 10)));
        }

        [Test]
        public void TheTextsFollowTheSettingsWhoeverChangesThem()
        {
            stage.Settings.Put("u_vid_fullscreen", 0f);
            stage.Open();
            int y = stage.Control("Windowed").Y;

            stage.Settings.PutOnly("u_vid_fullscreen", 1f);
            stage.Settings.PutOnly("u_usefancy2dgraphics", 0f);
            stage.Frame();

            Assert.That((stage.Control("FullScreen").Y, Backs()), Is.EqualTo((y, (0, 10))));
        }

        [Test]
        public void ThreeDimensionalSoundIsAlwaysOff() =>
            Choose(AUDIO, "u_msound_3d_provider", 2f, "Off", "Off", "u_msound_3d_provider 0", OKAY);

        [Test]
        public void SlidersBeginWithTheirSettingsAndGammaWithWhatIsInUse()
        {
            stage.Settings.PutOnly("gl_gamma", 2.5f);
            stage.Settings.PutOnly("u_msound_musicvolume", 9f);
            stage.Settings.PutOnly("u_msound_dialogvolume", -1f);
            stage.Settings.PutOnly("u_msound_mastervolume", 0.57f);
            stage.Settings.PutOnly("u_msound_ambientvolume", 0.578f);

            stage.Open();

            Assert.That(Slider("GammaCorrection"), Is.EqualTo((75f, 25f)));
            Assert.That(Slider("MasterVolume"), Is.EqualTo((28f, 28f)), "whole");
            Assert.That(Slider("AmbientVolume"), Is.EqualTo((28f, 28f)), "28.9 is not 29 yet");
            Assert.That(Slider("CinematicVolume"), Is.EqualTo((50f, 50f)), "as above zero");
            Assert.That(Slider("MusicVolume"), Is.EqualTo((100f, 100f)), "not over the end");
        }

        [Test]
        public void WhatIsLostAsASettingIsKeptTakesNoStepOff()
        {
            stage.Settings.PutOnly("u_msound_mastervolume", 0.579999f);

            stage.Open();

            Assert.That(Slider("MasterVolume").Value, Is.EqualTo(29f));
        }

        [TestCase(VIDEO, "GammaCorrection", "gl_gamma", 1.6f, 2f)]
        [TestCase(AUDIO, "MasterVolume", "msound_mastervolume", 0.6f, 1f)]
        [TestCase(AUDIO, "AmbientVolume", "msound_ambientvolume", 0.6f, 1f)]
        [TestCase(AUDIO, "InterfaceVolume", "msound_interfacevolume", 0.6f, 1f)]
        [TestCase(AUDIO, "CinematicVolume", "msound_dialogvolume", 0.6f, 1f)]
        [TestCase(AUDIO, "MusicVolume", "msound_musicvolume", 0.6f, 1f)]
        public void ASliderIsSetByTheClickAndAsHeLetsGo(
            string column, string name, string setting, float first, float last)
        {
            stage.Open();
            stage.PointAt(column);
            float mark = stage.Slider(name).Bar.Mark;

            stage.Drag(name, 30);
            Assert.That(stage.Settings.Written(), Is.EqualTo(Both(setting, first)), "the click");
            stage.Drag(name, 40, 50);
            Assert.That(stage.Settings.Written(), Is.Empty, "while he drags");
            Assert.That(stage.Taken(), Is.Empty, "no sound yet");
            stage.LetGo(name);
            Assert.That(stage.Settings.Written(), Is.EqualTo(Both(setting, last)), "he lets go");
            Assert.That(stage.Taken(), Is.EqualTo(OKAY));
            Assert.That(stage.Slider(name).Bar.Mark, Is.EqualTo(mark), "the mark stays");

            stage.Drag(name, 30);
            Assert.That(stage.Settings.Written(), Is.EqualTo(Both(setting, first)), "the next click");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ASliderThatWentWhileHeWasHoldingItIsSetByTheNextClick(bool isWholePage)
        {
            stage.Open();
            stage.PointAt(AUDIO);
            stage.Drag("MusicVolume", 30, 60);
            if (isWholePage)
            {
                stage.Page.Hide();
                stage.Page.Show(0);
            }
            else
            {
                stage.PointAt(VIDEO);
            }

            stage.Settings.Written();
            stage.PointAt(AUDIO);

            stage.Drag("MusicVolume", 40);

            Assert.That(stage.Settings.Written(), Is.EqualTo(Both("msound_musicvolume", 0.8f)));
        }

        [Test]
        public void ASliderWithoutARangeChangesNothing()
        {
            stage.Settings.HasRanges = false;
            stage.Open();
            stage.PointAt(AUDIO);

            Assert.That(Slider("MusicVolume"), Is.EqualTo((0f, 0f)));
            stage.Drag("MusicVolume", 30);
            stage.LetGo("MusicVolume");
            Assert.That(stage.Settings.Written(), Is.Empty);

            stage.Click("Defaults");
            Assert.That(stage.Settings.Written(), Is.EqualTo("u_msound_3d_provider 0"));
        }

        [Test]
        public void DefaultsAreForTheVolumesAlone()
        {
            foreach (string name in new[]
            {
                "gl_gamma", "msound_mastervolume", "msound_ambientvolume", "msound_interfacevolume",
                "msound_dialogvolume", "msound_musicvolume",
            })
            {
                stage.Settings.Put("u_" + name, 1.8f);
            }

            stage.Open();
            stage.PointAt(AUDIO);

            stage.Click("Defaults");

            Assert.That(stage.Settings.Written(), Is.EqualTo(
                "msound_ambientvolume 0.4; msound_dialogvolume 0.8; msound_interfacevolume 0.7; "
                + "msound_mastervolume 0.5; msound_musicvolume 0.9; u_msound_3d_provider 0; "
                + "u_msound_ambientvolume 0.4; u_msound_dialogvolume 0.8; u_msound_interfacevolume 0.7; "
                + "u_msound_mastervolume 0.5; u_msound_musicvolume 0.9"));
            Assert.That(Slider("MasterVolume"), Is.EqualTo((25f, 90f)));
            Assert.That(Slider("MusicVolume"), Is.EqualTo((45f, 90f)));
            Assert.That(Slider("GammaCorrection"), Is.EqualTo((40f, 40f)));
            Assert.That(stage.Taken(), Is.EqualTo(OKAY));
        }

        [Test]
        public void AllIsReadAgainForAnotherUserAndWhenTheMenuOpens()
        {
            stage.Open();
            stage.Settings.Put("u_msound_musicvolume", 1f);
            stage.Settings.Put("u_savealways", 1f);
            stage.Page.Hide();
            stage.Page.Show(0);
            stage.Frame();
            Assert.That(Slider("MusicVolume"), Is.EqualTo((45f, 45f)), "it is the same menu");

            stage.Settings.User = "zoe";
            stage.Frame();
            Assert.That(Slider("MusicVolume"), Is.EqualTo((50f, 50f)));
            Assert.That(stage.Button("Anywhere").Y, Is.EqualTo(181));

            stage.Settings.Put("u_msound_musicvolume", 2f);
            stage.Page.Hide();
            stage.Open();
            Assert.That(Slider("MusicVolume"), Is.EqualTo((100f, 100f)));
        }

        // A click that makes one text another, writes this and has that heard and said.
        private void Choose(
            string column, string setting, float number, string text, string then, string written, string asked)
        {
            stage.Settings.Put(setting, number);
            stage.Open();
            stage.PointAt(column);
            int y = stage.Control(text).Y;

            stage.Click(text);

            Assert.That(stage.Control(then).Y, Is.EqualTo(y));
            Assert.That(stage.Settings.Written(), Is.EqualTo(written));
            Assert.That(string.Join("; ", stage.Asked.OrderByDescending(one => one)), Is.EqualTo(asked));
        }

        private (float Value, float Mark) Slider(string name) =>
            (stage.Slider(name).Bar.Value, stage.Slider(name).Bar.Mark);

        private static string Both(string setting, float number) =>
            FormattableString.Invariant($"{setting} {number:0.##}; u_{setting} {number:0.##}");

        private (int With, int All) Backs()
        {
            PushButton[] buttons = stage.Board.Controls.OfType<PushButton>().Where(one => one.Width == 110).ToArray();
            return (buttons.Count(one => one.HasBack), buttons.Length);
        }
    }
}
