using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The two setups of the view: their sliders, what is inverted, the borders, what is written.</summary>
    [TestFixture]
    public sealed class OptionViewTests
    {
        private const string EXPLORE = "ExploreMode", INTERACTIVE = "InteractiveMode";
        private const string INNER = "ScreenInnerBorder", OUTER = "ScreenOuterBorder";

        private OptionStage stage;

        [SetUp]
        public void SetUp() => stage = new OptionStage();

        [TestCase(EXPLORE, "40 50 25 20 30 35", true)]
        [TestCase(INTERACTIVE, "10 20 30 40 50 60 80 45", false)]
        public void SlidersBeginWithTheSettings(string name, string numbers, bool isInverted)
        {
            stage.OpenSetup(name);

            (string Name, int X, int Y, string Help)[] all =
            {
                ("Sensitivity", 279, 300, "AdjustYourOverallMouseSensitivity"),
                ("XSensitivity", 279, 328, "AdjustYourMouseXAxisSensitivity"),
                ("YSensitivity", 279, 356, "AdjustYourMouseYAxisSensitivity"),
                ("CameraLag", 459, 300, "CameraLagHelp"), ("CameraDistance", 459, 328, "CameraDistanceHelp"),
                ("CameraHeight", 459, 356, "CameraHeightHelp"),
                (INNER, 459, 384, "AdjustScreenCursorInsideBorderSize"),
                (OUTER, 459, 412, "AdjustScreenCursorOutsideBorderSensitivity"),
            };
            float[] values = numbers.Split(' ').Select(float.Parse).ToArray();
            for (int index = 0; index < values.Length; index++)
            {
                NumberSlider slider = stage.Slider(all[index].Name);
                (string _, int x, int y, string help) = all[index];
                Assert.That((slider.X, slider.Y, slider.Help), Is.EqualTo((x, y, help)));
                Assert.That((slider.Bar.Value, slider.Bar.Mark), Is.EqualTo((values[index], values[index])), help);
            }

            Assert.That(stage.Seen, Has.Length.EqualTo(values.Length + 4));
            PushButton inverted = stage.Button("inverted");
            Assert.That((inverted.X, inverted.Y, inverted.Width, inverted.Height, inverted.Help),
                Is.EqualTo((261, 360, 16, 16, "ToggleInvertingMouseYAxis")));
            AssertIsInverted(isInverted);
        }

        [Test]
        public void InvertedIsTurnedByAClick()
        {
            stage.OpenSetup(EXPLORE);

            stage.Click("inverted");
            AssertIsInverted(false);
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav"));
            Assert.That(stage.Button("Accept").IsDim, Is.False);

            stage.Click("inverted");
            AssertIsInverted(true);
            Assert.That(stage.Button("Accept").IsDim, "it is as it was");
        }

        [Test]
        public void AcceptNeedsASliderAwayFromItsMark()
        {
            stage.OpenSetup(INTERACTIVE);

            stage.Drag(OUTER, 46);
            stage.LetGo(OUTER);
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav"));
            Assert.That(stage.Button("Accept").IsDim, Is.False);
            stage.Drag(OUTER, 45);
            stage.LetGo(OUTER);

            Assert.That(stage.Button("Accept").IsDim);
        }

        [TestCase(EXPLORE, true, "u_e_cam_fardist 130; u_e_cam_lagfactor 10; u_e_cam_lift 7; u_e_m_pitch -2.5; "
            + "u_e_m_yaw 3; u_e_sensitivity 9")]
        [TestCase(EXPLORE, false, "u_e_cam_fardist 130; u_e_cam_lagfactor 10; u_e_cam_lift 7; u_e_m_pitch 2.5; "
            + "u_e_m_yaw 3; u_e_sensitivity 9")]
        [TestCase(INTERACTIVE, true, "u_i_cam_fardist 150; u_i_cam_ih 160; u_i_cam_iv 80; u_i_cam_lagfactor 20; "
            + "u_i_cam_lift 12; u_i_cam_oh 90; u_i_cam_ov 45; u_i_m_pitch -2.6; u_i_m_yaw 2.4; u_i_sensitivity 9")]
        public void AllIsWrittenWhenHeAccepts(string name, bool isInverted, string written)
        {
            stage.OpenSetup(name);
            stage.Drag("Sensitivity", 90);
            stage.LetGo("Sensitivity");
            if (isInverted != (name == EXPLORE))
            {
                stage.Click("inverted");
            }

            stage.Click("Accept");
            Assert.That(stage.Settings.Written(), Is.Empty, "not before");
            stage.Desk.Answer(0);

            Assert.That(stage.Settings.Written(), Is.EqualTo(written), "and nothing is put to use");
        }

        [Test]
        public void DefaultsMoveTheSlidersAndNotTheirMarks()
        {
            foreach (string name in
                new[] { "sensitivity", "m_yaw", "m_pitch", "cam_lagfactor", "cam_fardist", "cam_lift" })
            {
                stage.Settings.Put("u_e_" + name, 3f);
            }

            stage.OpenSetup(EXPLORE);
            AssertIsInverted(false);

            stage.Click("Defaults");
            stage.Desk.Answer(0);
            stage.Frame();

            string[] names =
            {
                "Sensitivity", "XSensitivity", "YSensitivity", "CameraLag", "CameraDistance", "CameraHeight",
            };
            var bars = names.Select(name => stage.Slider(name).Bar);
            Assert.That(bars.Select(bar => (bar.Value, bar.Mark)), Is.EqualTo(new[]
            {
                (40f, 30f), (50f, 50f), (25f, 50f), (20f, 6f), (30f, 0f), (35f, 15f),
            }));
            AssertIsInverted(true);
            Assert.That(stage.Button("Accept").IsDim, Is.False);
            Assert.That(stage.Settings.Written(), Is.Empty);
        }

        // Inner begins at 80 and outer at 45.
        [TestCase(INNER, 60, 60, 60, 45)]
        [TestCase(INNER, 40, 40, 40, 40)]
        [TestCase(INNER, 40, 70, 70, 40)]
        [TestCase(OUTER, 70, 70, 80, 70)]
        [TestCase(OUTER, 90, 90, 90, 90)]
        [TestCase(OUTER, 90, 50, 90, 50)]
        public void TheInnerBorderIsNeverBelowTheOuterOne(string name, int clicked, int last, int inner, int outer)
        {
            stage.OpenSetup(INTERACTIVE);

            stage.Drag(name, clicked, name == INNER ? 10 : 99, last);
            stage.LetGo(name);

            Assert.That((stage.Slider(INNER).Bar.Value, stage.Slider(OUTER).Bar.Value),
                Is.EqualTo(((float)inner, (float)outer)));
        }

        [TestCase(EXPLORE)]
        [TestCase(INTERACTIVE)]
        public void WaysGoRoundInTheTwoHalves(string name)
        {
            stage.OpenSetup(name);
            stage.Click("inverted");
            string[] mouse = { "Sensitivity", "XSensitivity", "inverted", "YSensitivity" };
            string[] camera = new[] { "CameraLag", "CameraDistance", "CameraHeight", INNER, OUTER }
                .Take(name == EXPLORE ? 3 : 5).ToArray();

            foreach (string[] ring in new[] { mouse, camera })
            {
                stage.Board.WithKeys = stage.Control(ring[0]);
                Assert.That(ring.Select(_ => stage.Press("DOWNARROW")), Is.EqualTo(ring.Skip(1).Append(ring[0])));
                Assert.That(ring.Select(_ => stage.Press("UPARROW")), Is.EqualTo(ring.Reverse()));
                foreach (string one in ring)
                {
                    Assert.That(Go(one, "TAB"), Is.EqualTo(ring == mouse ? "CameraLag" : "Accept"));
                    Assert.That(Go(one, "TAB", HeldKeys.Shift), Is.EqualTo(ring == mouse ? "Defaults" : "Sensitivity"));
                    Assert.That((Go(one, "LEFTARROW"), Go(one, "RIGHTARROW")), Is.EqualTo((one, one)), "not out");
                }
            }

            Assert.That((Go("Accept", "TAB", HeldKeys.Shift), Go("Defaults", "TAB")),
                Is.EqualTo(("CameraLag", "Sensitivity")));
        }

        private string Go(string from, string key, HeldKeys held = HeldKeys.None)
        {
            stage.Board.WithKeys = stage.Control(from);
            stage.Frame();
            return stage.Press(key, held);
        }

        private void AssertIsInverted(bool isInverted)
        {
            string picture = $"graphics/interface/fatstat/fs_check{(isInverted ? "on" : "off")}";
            PushButton button = stage.Button("inverted");
            Assert.That((button.Picture, button.BrightPicture, button.PressedPicture),
                Is.EqualTo((picture + ".tga", picture + "_hi.tga", picture + "_hi.tga")));
        }
    }
}
