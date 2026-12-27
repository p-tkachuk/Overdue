using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What the three setups have in common: how they open and close, their buttons, what is asked.</summary>
    [TestFixture]
    public sealed class OptionSetupTests
    {
        private const string KEYS = "ConfigureKeyboard", EXPLORE = "ExploreMode", INTERACTIVE = "InteractiveMode";
        private const string OKAY = "sound okay.wav";

        private OptionStage stage;

        [SetUp]
        public void SetUp() => stage = new OptionStage();

        [TestCase(KEYS, "list")]
        [TestCase(EXPLORE, "Sensitivity")]
        [TestCase(INTERACTIVE, "Sensitivity")]
        public void ItTakesThePlaceOfTheColumns(string name, string first)
        {
            stage.Open();
            stage.PointAt("GameOptions");
            stage.Click(name);

            Assert.That(stage.Taken(), Is.EqualTo(OKAY));
            Assert.That((stage.WithKeys, stage.Pointer), Is.EqualTo((first, Vector2.Zero)), "the pointer stays");
            Assert.That(stage.Page.First, Is.SameAs(stage.Control(first)));
            Assert.That(stage.Page.Last, Is.SameAs(stage.Control("Defaults")));
            Assert.That(stage.Desk.IsUserFixed);
            Assert.That(stage.Seen, Does.Not.Contain(name).And.Contains("Accept"));
            foreach (string column in new[] { "GameOptions", "VideoOptions", "AudioOptions" })
            {
                stage.PointAt(column);
                Assert.That(stage.Control(column).Help, Is.EqualTo("ModifyingSettings"));
                Assert.That(stage.Control(column).IsHidden || stage.Control(column).IsDim, Is.False, "for its help");
                Assert.That(stage.Seen, Does.Contain("Accept"), "none can be chosen");
                Assert.That(stage.WithKeys, Is.EqualTo(first), "none takes the keys");
            }
        }

        [Test]
        public void ItsButtonsAreThreeBars()
        {
            stage.OpenSetup(KEYS);

            string[] names = { "Accept", "Cancel", "Defaults" };
            Assert.That(names.Select(name => (stage.Button(name).X, stage.Button(name).Help)), Is.EqualTo(new[]
            {
                (265, "AcceptSettingsHelp"), (362, "CancelSettingsHelp"), (459, "LoadDefaultSettings"),
            }));
            foreach (PushButton button in names.Select(stage.Button))
            {
                Assert.That((button.Y, button.Width, button.Height, button.Font, button.IsStretched, button.HasBack),
                    Is.EqualTo((441, 96, 16, "_standardthin", false, true)));
                string[] pictures = { button.Picture, button.BrightPicture, button.PressedPicture, button.DimPicture };
                Assert.That(pictures, Is.EqualTo(
                    new[] { "", "mo", "hi", "dk" }.Select(end => $"graphics/interface/fatstat/fs_bar{end}.tga")));
            }
        }

        [TestCase(KEYS, "Cancel", OKAY)]
        [TestCase(EXPLORE, "Cancel", OKAY)]
        [TestCase(INTERACTIVE, "Cancel", OKAY)]
        [TestCase(KEYS, "ESCAPE", "")]
        [TestCase(EXPLORE, "ESCAPE", "")]
        public void WithoutAChangeItClosesAtOnce(string name, string by, string heard)
        {
            stage.OpenSetup(name);
            Assert.That(stage.Button("Accept").IsDim);
            stage.Taken();
            stage.Button("Accept").Clicked();
            Assert.That(stage.Taken(), Is.Empty, "ENTER, while it still has the keys");

            End(by);

            Assert.That(stage.Taken(), Is.EqualTo(heard));
            AssertIsClosed(name);
        }

        [Test]
        public void EscapeIsForTheSetupWhoeverHasTheKeys()
        {
            stage.OpenSetup(EXPLORE);
            var other = new PushButton(0, 400) { Text = "other" };
            stage.Board.Add(other);
            stage.Board.WithKeys = other;
            stage.Frame();

            Assert.That(stage.Page.Press("LEFTARROW", HeldKeys.None), Is.False, "this one is for others");
            Assert.That(stage.Page.Press("ESCAPE", HeldKeys.None));
            Assert.That(stage.Desk.IsUserFixed, Is.False);
        }

        [TestCase(KEYS)]
        [TestCase(EXPLORE)]
        public void WhoGetsTheKeysAsItOpensLosesThemWhenHePointsAway(string name)
        {
            stage.Open();
            stage.PointAt(name);
            stage.Button(name).Clicked();
            stage.PointAtNothing();

            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
            Assert.That(stage.Page.Press("LEFTARROW", HeldKeys.None), Is.False);
            stage.Frame();
            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
            Assert.That(stage.Desk.IsUserFixed, "the setup is still open");
        }

        // Which answer, whether anything is written, and whether the setup is closed then.
        [TestCase(KEYS, "Accept", 0, true, true)]
        [TestCase(KEYS, "Accept", 1, false, false)]
        [TestCase(KEYS, "Accept", 2, false, true)]
        [TestCase(KEYS, "Cancel", 0, false, true)]
        [TestCase(KEYS, "Cancel", 1, false, false)]
        [TestCase(KEYS, "ESCAPE", 0, false, true)]
        [TestCase(EXPLORE, "Accept", 0, true, true)]
        [TestCase(EXPLORE, "Accept", 1, false, false)]
        [TestCase(EXPLORE, "Accept", 2, false, true)]
        [TestCase(EXPLORE, "Cancel", 0, false, true)]
        [TestCase(EXPLORE, "ESCAPE", 1, false, false)]
        [TestCase(INTERACTIVE, "Accept", 0, true, true)]
        [TestCase(INTERACTIVE, "Cancel", 0, false, true)]
        public void WithAChangeHeIsAsked(string name, string by, int answer, bool isWritten, bool isClosed)
        {
            stage.OpenSetup(name);
            Change(name);
            Assert.That(stage.Button("Accept").IsDim, Is.False);

            End(by);
            string of = name == KEYS ? "Controls" : "Analog", what = by == "Accept" ? "Accept" : "Abort";
            Assert.That(stage.Taken(), Is.EqualTo($"{(by == "ESCAPE" ? "" : OKAY + "; ")}ask {what}Changes"));
            string yes = name == KEYS ? $"{what}ChangesMadeToControlSettings" : $"{what}AnalogHelp";
            string no = name == KEYS ? "KeepModifyingControlSettings" : "KeepModifyingAnalogDeviceSettings";
            var answers = new List<string> { "Yes " + yes, "No " + no };
            if (by == "Accept")
            {
                answers.Add("Cancel " + (name == KEYS ? "AbortControlSetupHelp" : "AbortAnalogSetupHelp"));
            }

            AssertIsAsked($"{what}{of}Question", answers.ToArray());

            stage.Desk.Answer(answer);
            stage.Frame();

            Assert.That((stage.Settings.Written() + stage.Taken()).Length > 0, Is.EqualTo(isWritten));
            if (isClosed)
            {
                AssertIsClosed(name);
            }
            else
            {
                Assert.That(stage.Desk.IsUserFixed);
                Assert.That(stage.Button("Accept").IsDim, Is.False, "the change is still there");
            }
        }

        [TestCase(KEYS, "DefaultControlsQuestion", "LoadDefaulsForYourControlSettings", "DefaultControlsNoHelp")]
        [TestCase(EXPLORE, "DefaultAnalogQuestion", "DefaultAnalogYesHelp", "DefaultAnalogNoHelp")]
        [TestCase(INTERACTIVE, "DefaultAnalogQuestion", "DefaultAnalogYesHelp", "DefaultAnalogNoHelp")]
        public void DefaultsAreAskedForToo(string name, string help, string yes, string no)
        {
            stage.OpenSetup(name);

            stage.Click("Defaults");

            Assert.That(stage.Taken(), Is.EqualTo($"{OKAY}; ask ReloadDefaultValues"));
            AssertIsAsked(help, "Yes " + yes, "No " + no);
            stage.Desk.Answer(1);
            stage.Frame();
            Assert.That(stage.Button("Accept").IsDim, "nothing has changed");
        }

        [TestCase(KEYS, true, "UnsavedExit")]
        [TestCase(EXPLORE, false, "UnsavedPage")]
        public void HeIsAskedBeforeHeLeavesWithAChange(string name, bool closes, string words)
        {
            int gone = 0;
            stage.OpenSetup(name);
            Assert.That(stage.Page.MayLeave(closes, () => gone++), "nothing has changed");
            Change(name);

            Assert.That(stage.Page.MayLeave(closes, () => gone++), Is.False);
            Assert.That(stage.Taken(), Is.EqualTo($"ask {words}Warning"));
            AssertIsAsked(words + "Question", $"Yes {words}YesHelp", $"No {words}NoHelp");
            stage.Desk.Answer(1);
            Assert.That((gone, stage.Desk.IsUserFixed), Is.EqualTo((0, true)));

            stage.Page.MayLeave(closes, () => gone++);
            stage.Desk.Answer(0);

            Assert.That((gone, stage.Desk.IsUserFixed), Is.EqualTo((1, false)));
            Assert.That(stage.Page.MayLeave(closes, () => gone++), "there is no setup any more");
            Assert.That(stage.Settings.Written(), Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ItIsGoneWithThePageAndWithTheUser(bool isHidden)
        {
            stage.OpenSetup(EXPLORE);
            Change(EXPLORE);

            if (isHidden)
            {
                stage.Page.Hide();
                Assert.That(stage.Board.Controls, Is.Empty);
                Assert.That(stage.Desk.IsUserFixed, Is.False);
                stage.Page.Show(0);
            }

            stage.Settings.User = "zoe";
            stage.Board.WithKeys = null;
            stage.Frame();

            Assert.That((stage.Desk.IsUserFixed, stage.WithKeys, stage.Seen.Length), Is.EqualTo((false, "nobody", 0)));
            Assert.That(stage.Control("GameOptions").Help, Is.Null);
            Assert.That(stage.Taken() + stage.Settings.Written(), Is.Empty);
        }

        [Test]
        public void EachTimeItBeginsAnew()
        {
            stage.OpenSetup(EXPLORE);
            Change(EXPLORE);
            End("Cancel");
            stage.Desk.Answer(0);
            stage.Frame();

            stage.Click(EXPLORE);

            Assert.That(stage.Slider("Sensitivity").Bar.Value, Is.EqualTo(40f));
            Assert.That(stage.Button("Accept").IsDim);
        }

        private void Change(string name)
        {
            if (name == KEYS)
            {
                stage.List.Chosen = 0;
                stage.List.Started();
                stage.Desk.Bring("x");
                stage.Frame();
            }
            else
            {
                stage.Drag("Sensitivity", 77);
                stage.LetGo("Sensitivity");
            }

            stage.Asked.Clear();
        }

        private void End(string by)
        {
            if (by == "ESCAPE")
            {
                Assert.That(stage.Page.Press(by, HeldKeys.None));
                stage.Frame();
            }
            else
            {
                stage.Click(by);
            }
        }

        private void AssertIsAsked(string help, params string[] answers)
        {
            Assert.That((stage.Desk.Question.Title, stage.Desk.Question.Help), Is.EqualTo(((string)null, help)));
            Assert.That(stage.Desk.Question.Answers.Select(one => $"{one.Name} {one.Help}"), Is.EqualTo(answers));
        }

        private void AssertIsClosed(string name)
        {
            Control opener = stage.Control(name);
            Assert.That(stage.WithKeys, Is.EqualTo(name));
            Assert.That(stage.Pointer, Is.EqualTo(new Vector2(opener.X + 5, opener.Y + 5)), "the pointer goes along");
            Assert.That(stage.Seen.OrderBy(one => one), Is.EqualTo(
                new[] { KEYS, EXPLORE, INTERACTIVE, "TimeMinders", "VoiceOversOnly" }.OrderBy(one => one)));
            Assert.That(stage.Desk.IsUserFixed, Is.False);
            Assert.That(stage.Control("VideoOptions").Help, Is.Null);
        }
    }
}
