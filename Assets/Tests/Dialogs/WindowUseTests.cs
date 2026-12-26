using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;

namespace Overdue.Tests
{
    /// <summary>
    /// What the player does with the windows: which one he points at, and clicks. A window without a place
    /// reaches from 160, 24 to 480, 144 here. With a body of one line its first choice is from 176, 55 to 464, 70, and
    /// the next is 15 below.
    /// </summary>
    public sealed class WindowUseTests
    {
        private static readonly Vector4 BRIGHT = new Vector4(1f, 0.85f, 0.4f, 1f);

        private WindowStage stage;

        [SetUp]
        public void SetUp() => stage = new WindowStage();

        [Test]
        public void TheChoiceUnderThePointerIsBrightAndHasAnotherMark()
        {
            stage.Add(1, "Body", "Yes", "No");
            stage.Frame();

            Painted painted = stage.Point(300f, 80f);

            Assert.That(painted.Rows, Is.EqualTo(new[]
            {
                "176,40 Body", "176,60 " + WindowStage.MARK + "Yes", "176,75 " + WindowStage.MARK_POINTED_AT + "No",
            }));
            Assert.That(painted.Letter('N').First.Color, Is.EqualTo(BRIGHT));
            Assert.That(painted.Letter('Y').First.Color, Is.EqualTo(Vector4.One));
            Assert.That(painted.Letter(WindowStage.MARK_POINTED_AT).First.Color, Is.EqualTo(Vector4.One));
        }

        [TestCase(176f, 55f, 0)]
        [TestCase(464f, 70f, 0)]
        [TestCase(300f, 70.5f, 1)]
        [TestCase(464f, 85f, 1)]
        [TestCase(175f, 60f, -1)]
        [TestCase(465f, 60f, -1)]
        [TestCase(300f, 54f, -1)]
        [TestCase(300f, 86f, -1)]
        public void AChoiceReachesFromTheGapAboveItOverTheWholeRow(float x, float y, int choice)
        {
            stage.Add(1, "Body", "Yes", "No");
            stage.Frame();
            stage.Click(x, y);

            Assert.That(stage.Asked, choice < 0 ? Is.Empty : Is.EqualTo(new[] { $"choose 1 {choice}" }));
        }

        [Test]
        public void ChoicesAreKnownByTheirNumbers()
        {
            stage.Add(1, "Body").Choices = new[] { new PageChoice(2, "Yes"), new PageChoice(5, "No") };
            stage.Frame();
            stage.Click(200f, 80f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 1 5" }));
        }

        [Test]
        public void AClickGoesOnWhereNothingIsToBeChosen()
        {
            stage.Add(1, "Body");
            stage.Frame();
            stage.Click(480f, 144f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 1" }));
        }

        [Test]
        public void AClickBesideTheWindowsDoesNothing()
        {
            stage.Add(1, "Body");
            stage.Frame();
            stage.Click(480.5f, 100f);
            stage.Click(200f, 23f);

            Assert.That(stage.Asked, Is.Empty);
        }

        [Test]
        public void AClickShowsATextThatAppearsAndNothingElse()
        {
            stage.Add(1, "abcdefgh", "Yes").Opened = stage.Story.Played;
            stage.Frame(10);
            stage.Pointer.Buttons = 1;

            Painted painted = stage.Point(200f, 60f);

            Assert.That(stage.Asked, Is.Empty);
            Assert.That(painted.Rows[0], Is.EqualTo("176,40 abcdefgh"));
            Assert.That(painted.Rows, Has.Length.EqualTo(2));
            stage.Pointer.Buttons = 0;
            stage.Frame(1);
            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 1 0" }));
        }

        [Test]
        public void AClickGoesByHowTheTextWasPaintedLast()
        {
            // The text is all there a tenth of a second after the window opened: between the two frames.
            stage.Add(1, "abcdefgh").Opened = stage.Story.Played;
            stage.Frame(90);
            stage.Pointer.Buttons = 1;
            stage.Point(200f, 60f);
            Assert.That(stage.Asked, Is.Empty);

            stage.Pointer.Buttons = 0;
            stage.Frame();
            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 1" }));
        }

        [Test]
        public void AChoiceThatIsNotPaintedYetIsPointedAtAllTheSame()
        {
            // So the click goes to the second window, whose text appears, and not to the first.
            stage.Add(1, "first");
            stage.Add(2, "abcdefghijklmnopqrstuvwxyz", "Yes").Opened = stage.Story.Played;
            stage.Frame(10);
            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Is.Empty);

            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 2 0" }));
        }

        [Test]
        public void AButtonThatStaysDownIsOneClick()
        {
            stage.Add(1, "Body");
            stage.Frame();
            stage.Pointer.Buttons = 1;
            stage.Point(200f, 60f);
            stage.Point(210f, 60f);

            Assert.That(stage.Asked, Has.Count.EqualTo(1));
        }

        [TestCase(2)]
        [TestCase(4)]
        public void OnlyTheLeftButtonClicks(int button)
        {
            stage.Add(1, "Body");
            stage.Frame();
            stage.Pointer.Buttons = button;
            stage.Point(200f, 60f);
            Assert.That(stage.Asked, Is.Empty);

            stage.Pointer.Buttons = button + 1;
            stage.Frame();
            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 1" }));
        }

        [Test]
        public void AButtonThatWasDownBeforeTheWindowOpenedIsNoClick()
        {
            stage.Pointer.Buttons = 1;
            stage.Point(200f, 60f);
            stage.Add(1, "Body");
            stage.Frame();
            stage.Frame();

            Assert.That(stage.Asked, Is.Empty);
        }

        [Test]
        public void AWindowIsPointedAtOnceItWasSeen()
        {
            stage.Add(1, "Body");
            stage.Pointer.Buttons = 1;
            stage.Point(200f, 60f);

            Assert.That(stage.Asked, Is.Empty);
        }

        [Test]
        public void OfWindowsOverEachOtherTheFirstHasThePointerAndLiesOnTop()
        {
            stage.Add(1, "first");
            stage.Add(2, "second");
            stage.Add(3, "third");
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "176,40 firstsecondthird" }), "by their places");

            Assert.That(stage.Point(200f, 60f).Rows, Is.EqualTo(new[] { "176,40 secondthirdfirst" }));
            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 1" }));
        }

        [Test]
        public void AWindowKeepsThePointerWhileItIsOnOneOfItsChoices()
        {
            // The second lies below the first one, and its choice begins above the end of the first.
            stage.Add(1, "first");
            WindowPage second = stage.Add(2, "second", "Yes");
            second.Top = 100;
            stage.Frame();
            stage.Point(200f, 160f);

            Painted painted = stage.Point(200f, 140f);

            Assert.That(painted.Rows.Last(), Does.EndWith("Yes"));
            stage.Click(200f, 140f);
            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 2 0" }));
        }

        [Test]
        public void AWindowKeepsThePointerAlsoWhereALaterOneHasAChoice()
        {
            // The first begins further left, and is pointed at there before the pointer comes to where both are.
            stage.Add(1, "first", "Yes").Left = 100;
            stage.Add(2, "second", "No");
            stage.Frame();
            stage.Point(120f, 60f);
            stage.Click(200f, 60f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 1 0" }));
        }

        [Test]
        public void TheLastWindowGetsThePointerWhenItComesToOneOfItsChoices()
        {
            stage.Add(1, "first", "Yes");
            stage.Add(2, "second", "No");
            stage.Frame();
            stage.Click(200f, 60f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 2 0" }));
        }

        [Test]
        public void AWindowThatWasLeftDoesNotKeepThePointer()
        {
            // The first is alone at the left. Coming from there, the pointer gets to a choice of the last one.
            stage.Add(1, "first", "Yes").Left = 100;
            stage.Add(2, "second", "No");
            stage.Add(3, "third", "Perhaps").Left = 170;
            stage.Frame();
            stage.Point(110f, 60f);
            stage.Click(470f, 60f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "choose 3 0" }));
        }

        [Test]
        public void AWindowLosesThePointerBesideItsChoices()
        {
            stage.Add(1, "first");
            WindowPage second = stage.Add(2, "second", "Yes");
            second.Top = 100;
            stage.Frame();
            stage.Point(200f, 160f);
            stage.Click(165f, 140f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 1" }));
        }

        [TestCase(WindowTraits.Aside)]
        [TestCase(WindowTraits.Backdrop)]
        public void AWindowThatTakesNothingIsClickedThrough(WindowTraits traits)
        {
            stage.Add(1, "first").Traits = traits;
            stage.Add(2, "second");
            stage.Frame();
            stage.Click(200f, 60f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 2" }));
        }

        [Test]
        public void SubtitlesAreSeenOnlyWhileTheyAreWanted()
        {
            stage.Add(1, "Body").Traits = WindowTraits.Subtitle | WindowTraits.Whole;

            Assert.That(stage.Frame().Cutouts, Is.Empty);
            stage.HasSubtitles = true;
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "176,40 Body" }));
        }

        [Test]
        public void ASubtitleUnderThePointerTakesTheClick()
        {
            stage.Add(1, "first").Traits = WindowTraits.Subtitle;
            stage.Add(2, "second");
            stage.Frame();
            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 2" }), "it does not show");

            stage.HasSubtitles = true;
            stage.Frame();
            stage.Click(200f, 60f);
            Assert.That(stage.Asked.Last(), Is.EqualTo("go on 1"));

            stage.HasSubtitles = false;
            stage.Frame();
            stage.Click(200f, 60f);
            Assert.That(stage.Asked.Last(), Is.EqualTo("go on 2"), "it does not show any more");
        }
    }
}
