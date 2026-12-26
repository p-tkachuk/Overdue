using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;

namespace Overdue.Tests
{
    /// <summary>
    /// Title, body and choices: where they stand, in which font and colour, and how a body appears. The text of a
    /// window without a place begins at 176, 40, and ends before 464.
    /// </summary>
    public sealed class WindowTextTests
    {
        private static readonly Vector4 BRIGHT = new Vector4(1f, 0.85f, 0.4f, 1f);

        private WindowStage stage;

        [SetUp]
        public void SetUp() => stage = new WindowStage();

        [Test]
        public void HalfALineLiesBetweenTitleBodyAndChoices()
        {
            stage.Add(1, "Body", "Yes", "No").Title = "Title";

            Painted painted = stage.Frame();

            Assert.That(painted.Rows, Is.EqualTo(new[]
            {
                "176,40 Title", "176,55 Body", "176,75 " + WindowStage.MARK + "Yes",
                "176,90 " + WindowStage.MARK + "No",
            }));
            Assert.That(painted.Letter('Y').First.Place.X, Is.EqualTo(192f));
        }

        [Test]
        public void ATitleAloneHasNothingBelowIt()
        {
            WindowPage page = stage.Add(1, string.Empty, "Yes");
            page.Title = "Title";

            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "176,40 Title", "176,55 " + WindowStage.MARK + "Yes" }));
        }

        [Test]
        public void HalfALineIsCutToAWholeNumber()
        {
            // A line of 12 and one between make 13, and half of that 6.
            stage.Shelf.AddFont("other", 5, 12);
            WindowPage page = stage.Add(1, "Body");
            page.Title = "Title";
            page.Font = "other";

            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "176,40 Title", "176,59 Body" }));
        }

        [Test]
        public void ATitleIsBright()
        {
            stage.Add(1, "Body", "Yes").Title = "Title";

            Painted painted = stage.Frame();

            Assert.That(painted.Letter('T').First.Color, Is.EqualTo(BRIGHT));
            Assert.That(painted.Letter('B').First.Color, Is.EqualTo(Vector4.One));
            Assert.That(painted.Letter('Y').First.Color, Is.EqualTo(Vector4.One));
        }

        [Test]
        public void TextStaysWithinTheRims()
        {
            // The room between them is 68 wide: eleven letters take 66, and twelve 72.
            stage.Add(1, "abcdefghijk abcde abcdef").Width = 100;

            Assert.That(
                stage.Frame().Rows, Is.EqualTo(new[] { "286,40 abcdefghijk", "286,50 abcde", "286,60 abcdef" }));
        }

        [Test]
        public void TheLinesOfAChoiceStandBelowEachOther()
        {
            stage.Add(1, string.Empty, "abcdefg hij").Width = 100;

            Assert.That(stage.Frame().Rows, Is.EqualTo(new[]
            {
                "286,45 " + WindowStage.MARK + "abcdefg", "302,55 hij",
            }));
        }

        [Test]
        public void TextEndsWithAGivenHeight()
        {
            // The top of a line has to be 16 above the end of the window: at 84.
            WindowPage page = stage.Add(1, string.Join("\n", Enumerable.Repeat("a", 20)), "Yes");
            (page.Top, page.Height) = (0, 60);

            Painted painted = stage.Frame();

            Assert.That(painted.Things, Is.EqualTo(new[] { "box 160 0 480 60" }));
            Assert.That(painted.Rows, Is.EqualTo(new[]
            {
                "176,16 a", "176,26 a", "176,36 a", "176,56 " + WindowStage.MARK,
            }));
        }

        [Test]
        public void TextWithoutAGivenHeightEndsToo()
        {
            stage.Add(1, string.Join("\n", Enumerable.Repeat("a", 60))).Top = 10;

            Painted painted = stage.Frame();

            // 360 below the top of the window, less the rim.
            Assert.That(painted.Rows, Has.Length.EqualTo(33));
            Assert.That(painted.Rows.Last(), Is.EqualTo("176,346 a"));
            Assert.That(painted.Things, Is.EqualTo(new[] { "box 160 10 480 372" }));
        }

        [Test]
        public void AWindowThatNamesNoFontHasTheUsualOne()
        {
            stage.Shelf.AddFont("prochars", 9, 9);
            stage.Shelf.AddFont("_default_font", 7, 9);
            stage.Add(1, "ab").Font = string.Empty;

            Assert.That(stage.Frame().Lefts, Is.EqualTo(new[] { 176f, 186f }));
        }

        [Test]
        public void AWindowWhoseFontIsMissingHasTheSpareOne()
        {
            stage.Shelf.AddFont("prochars", 9, 9);
            stage.Shelf.AddFont("_default_font", 7, 9);
            stage.Add(1, "ab").Font = "nowhere";

            Assert.That(stage.Frame().Lefts, Is.EqualTo(new[] { 176f, 184f }));
        }

        [Test]
        public void AWindowWithoutAnyFontIsNotShown()
        {
            stage.Add(1, "ab").Font = "nowhere";

            Assert.That(stage.Frame().Cutouts, Is.Empty);
            stage.Click(200f, 50f);
            Assert.That(stage.Asked, Is.Empty);
        }

        [TestCase(0, "")]
        [TestCase(12, "")]
        [TestCase(13, "176,40 a")]
        [TestCase(99, "176,40 abcdefg")]
        [TestCase(100, "176,40 abcdefgh")]
        [TestCase(5000, "176,40 abcdefgh")]
        public void ABodyAppearsWithEightyLettersASecond(int milliseconds, string rows)
        {
            stage.Add(1, "abcdefgh").Opened = stage.Story.Played;

            Assert.That(string.Join("|", stage.Frame(milliseconds).Rows), Is.EqualTo(rows));
        }

        [Test]
        public void TheTitleIsThereAtOnceAndTheChoicesWait()
        {
            WindowPage page = stage.Add(1, "abcdefgh", "Yes");
            page.Title = "Title";
            page.Opened = stage.Story.Played;

            Painted before = stage.Frame(50), last = stage.Frame(50), after = stage.Frame(1);

            Assert.That(before.Rows, Is.EqualTo(new[] { "176,40 Title", "176,55 abcd" }));
            Assert.That(last.Rows, Is.EqualTo(new[] { "176,40 Title", "176,55 abcdefgh" }));
            Assert.That(after.Rows, Has.Length.EqualTo(3));
        }

        [Test]
        public void TheBoxHasItsSizeWhileTheTextAppears()
        {
            stage.Add(1, string.Join("\n", Enumerable.Repeat("a", 12)), "Yes").Opened = stage.Story.Played;

            Assert.That(stage.Frame(10).Things, Is.EqualTo(new[] { "box 160 24 480 196" }));
        }

        [Test]
        public void ChoicesThatAreHiddenLeaveTheGapBelowTheBody()
        {
            stage.Add(1, string.Join("\n", Enumerable.Repeat("a", 12))).HasChoices = true;

            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "box 160 24 480 181" }));
        }

        [Test]
        public void ATextCanBeThereAtOnce()
        {
            WindowPage page = stage.Add(1, "abcdefgh", "Yes");
            page.Opened = stage.Story.Played;
            page.Traits = WindowTraits.Whole;

            Assert.That(
                stage.Frame(0).Rows,
                Is.EqualTo(new[] { "176,40 abcdefgh", "176,60 " + WindowStage.MARK + "Yes" }));
        }

        [Test]
        public void WhatHasAppearedStaysWhenTheTextGrows()
        {
            WindowPage page = stage.Add(1, "ab");
            page.Opened = stage.Story.Played;
            stage.Frame(50);
            page.Body = "abcdefghij";

            Assert.That(stage.Frame(1).Rows, Is.EqualTo(new[] { "176,40 abcdefghij" }));
        }

        [Test]
        public void AWindowThatOpensAnewAppearsAnew()
        {
            WindowPage page = stage.Add(1, "abcdefgh");
            stage.Frame();
            page.Opened = stage.Story.Played;

            Assert.That(stage.Frame(50).Rows, Is.EqualTo(new[] { "176,40 abcd" }));
        }

        [Test]
        public void EachStoryBeginsItsWindowsAnew()
        {
            WindowPage page = stage.Add(1, "abcdefgh");
            page.Opened = stage.Story.Played;
            stage.Frame(0);
            Assert.That(stage.Click(200f, 50f).Rows, Is.EqualTo(new[] { "176,40 abcdefgh" }), "the click has shown it");

            stage.Windows.Begin(stage.Story, stage);

            Assert.That(stage.Frame(10).Rows, Is.EqualTo(new[] { "176,40 abcd" }));
        }
    }
}
