using System.Linq;
using NUnit.Framework;
using Overdue.Dialogs;

namespace Overdue.Tests
{
    /// <summary>What an open window shows, and what the player does with it.</summary>
    public sealed class DialogPageTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void TitlesAndBodiesArePutTogether()
        {
            stage.Level.Window(
                "1:1", Record.Title("%s "), Record.Title("says", "x"), Record.Title("asks", new Sum("x", "==", 0)),
                Record.Body("One. "), Record.Body("Not two. ", 0), Record.Body("%d.", null, new object[] { "x" }));
            stage.Enter().Do("1:1");

            Assert.That(stage.Page("1:1").Title, Is.EqualTo("%s asks"));
            Assert.That(stage.Page("1:1").Body, Is.EqualTo("One. 0."));

            stage.Run.Set("x", 3);
            Assert.That(stage.Page("1:1").Title, Is.EqualTo("%s says"));
            Assert.That(stage.Page("1:1").Body, Is.EqualTo("One. 3."));
        }

        [Test]
        public void WhatTheFileSaysOfAWindowIsTold()
        {
            stage.Level.Window(
                "1:1", Record.Place(10.9f, -20.9f, null, new Sum("x", "+", 1)), Record.Style("wood"),
                Record.Font("large"), Record.Colors(1, 2, 3, 0xFF112233), Record.Flags(2 | 4 | 0x40000000));
            stage.Enter().Run.Set("x", 99);
            stage.Story.Played = 5;
            stage.Do("1:1");

            WindowPage page = stage.Page("1:1");
            Assert.That(page.Opened, Is.EqualTo(5));
            Assert.That(page.Traits, Is.EqualTo(WindowTraits.NoBox | WindowTraits.Whole | WindowTraits.Aside));
            Assert.That(
                new[] { page.Left, page.Top, page.Width, page.Height },
                Is.EqualTo(new int?[] { 10, -20, null, 100 }));
            Assert.That(page.Style + " " + page.Font, Is.EqualTo("wood large"));
            Assert.That(page.Colors, Is.EqualTo(new[] { 1u, 2u, 3u, 0xFF112233u }));
        }

        [TestCase(0x20u, WindowTraits.Subtitle)]
        [TestCase(0x20000000u, WindowTraits.Backdrop)]
        [TestCase(0x18u, WindowTraits.None)]
        public void TheOtherTraitsAreToldToo(uint flags, WindowTraits expected)
        {
            stage.Level.Window("1:1", Record.Flags(flags));
            stage.Enter().Do("1:1");

            Assert.That(stage.Page("1:1").Traits, Is.EqualTo(expected));
        }

        [Test]
        public void AnEmptyWindowHasNothing()
        {
            stage.Level.Window("1:1");
            stage.Enter().Do("1:1");

            WindowPage page = stage.Page("1:1");
            Assert.That(page.Title + page.Body + page.Style + page.Font, Is.EqualTo(string.Empty));
            Assert.That(page.Choices.Count + page.Pictures.Count + page.Prints.Count, Is.EqualTo(0));
            Assert.That(page.Left ?? page.Top ?? page.Width ?? page.Height, Is.Null);
            Assert.That(page.Colors, Is.Null);
            Assert.That(page.HasChoices, Is.False);
        }

        [Test]
        public void PagesComeByTheirPlaces()
        {
            stage.Level.Window("1:1").Window("1:2");
            stage.Enter().Do("1:2");
            stage.Do("1:1");

            Assert.That(stage.Run.Pages().Select(one => one.Window), Is.EqualTo(new[] { 10002, 10001 }));
        }

        [Test]
        public void PicturesHaveTheirPlaceAndSize()
        {
            stage.Level.Window(
                "1:1", Record.Picture("a/one", new object[] { "x", 2.9f, 30, 40.9f }),
                Record.Picture("a/two", new object[] { null, 5, 30, null }),
                Record.Picture("a/hidden", new object[] { 1, 1 }, false, 0),
                Record.Picture("a/back", new object[] { 0, 0 }, true));
            stage.Enter().Run.Set("x", -7.9);
            stage.Do("1:1");

            var pictures = stage.Page("1:1").Pictures;
            Assert.That(pictures.Select(one => one.Name), Is.EqualTo(new[] { "a/one", "a/two", "a/back" }));
            Assert.That(pictures.Select(one => one.Left), Is.EqualTo(new[] { -7, 0, 0 }));
            Assert.That(pictures.Select(one => one.Top), Is.EqualTo(new[] { 2, 5, 0 }));
            Assert.That(pictures.Select(one => one.Width), Is.EqualTo(new int?[] { 30, null, null }));
            Assert.That(pictures.Select(one => one.Height), Is.EqualTo(new int?[] { 40, null, null }));
            Assert.That(pictures.Select(one => one.IsBehind), Is.EqualTo(new[] { false, false, true }));
        }

        [TestCase("faces/bob$number$", "faces/bob12")]
        [TestCase("faces/$number$/bob", "faces/12/bob")]
        [TestCase("faces/bob", "faces/bob")]
        public void APictureCanBeNamedByVariables(string name, string expected)
        {
            stage.Level.Window("1:1", Record.Picture(name, new object[] { 0, 0 }));
            stage.Enter().Run.Set("number", 12);
            stage.Do("1:1");

            Assert.That(stage.Page("1:1").Pictures.Single().Name, Is.EqualTo(expected));
        }

        [Test]
        public void LinesStandAtTheirPlaces()
        {
            stage.Level.Window(
                "1:1", Record.Print("%d left", "small", new object[] { 5.9f, 6, 0.5f, 1, 0.25f, 0 }, null, "x"),
                Record.Print("hidden", null, new object[] { 1, 2, 1, 1, 1, 1 }, 0),
                Record.Print("plain", null, new object[0]));
            stage.Enter().Run.Set("x", 4);
            stage.Do("1:1");

            var lines = stage.Page("1:1").Prints;
            Assert.That(lines.Select(one => one.Text), Is.EqualTo(new[] { "4 left", "plain" }));
            Assert.That(lines.Select(one => one.Font), Is.EqualTo(new[] { "small", string.Empty }));
            Assert.That(new[] { lines[0].Left, lines[0].Top }, Is.EqualTo(new[] { 5, 6 }));
            Assert.That(
                new[] { lines[0].Red, lines[0].Green, lines[0].Blue, lines[0].Alpha },
                Is.EqualTo(new[] { 1f, 0.25f, 0f, 0.5f }));
        }

        [Test]
        public void AChoiceClosesTheWindowAndRunsWhatIsBehindIt()
        {
            AddChoices();
            Assert.That(stage.Page("1:1").Choices.Select(one => one.Number), Is.EqualTo(new[] { 0, 2, 3 }));
            Assert.That(stage.Page("1:1").Choices.Select(one => one.Text), Is.EqualTo(new[] { "Yes", "No", "Leave" }));

            stage.Run.Choose(10001, 2);

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "last", "no" }));
            Assert.That(stage.Open, Is.Empty);
        }

        [Test]
        public void AWindowHasChoicesAlsoWhenItOffersNone()
        {
            stage.Level.Window("1:1", Record.Choice("Not now", "1:3", 0)).Window("1:2", Record.Choice("Yes", "1:3"));
            stage.Enter().Do("1:1");
            stage.Do("1:2");

            Assert.That(stage.Page("1:1").Choices, Is.Empty);
            Assert.That(stage.Page("1:1").HasChoices, Is.True);
            Assert.That(stage.Page("1:2").HasChoices, Is.True);
        }

        [Test]
        public void AChoiceWithNothingBehindItOnlyCloses()
        {
            AddChoices();

            stage.Run.Choose(10001, 3);

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "last" }));
            Assert.That(stage.Open, Is.Empty);
        }

        [Test]
        public void WhatIsNotOfferedCannotBeChosen()
        {
            AddChoices();

            stage.Run.Choose(10001, 1);
            stage.Run.Choose(10001, 4);
            stage.Run.Choose(10001, -1);
            stage.Run.Choose(10002, 0);
            stage.Run.GoOn(10001);

            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001 }));
        }

        [Test]
        public void WithoutChoicesTheNextEntryFollows()
        {
            stage.Level
                .Window("1:1", Record.Next("1:2"), Record.Choice("Not now", "1:3", 0), Record.Last("1:3"))
                .Window("1:2")
                .Switch("1:3", Command.Line("last"));
            stage.Enter().Do("1:1");

            stage.Run.GoOn(10001);
            Assert.That(stage.Open, Is.EqualTo(new[] { 10002 }));
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "last" }));

            stage.Run.GoOn(10002);
            stage.Run.GoOn(10002);
            Assert.That(stage.Open, Is.Empty);
        }

        private void AddChoices()
        {
            stage.Level
                .Window(
                    "1:1", Record.Choice("Yes", "1:2"), Record.Choice("Perhaps", "1:2", 0), Record.Choice("No", "1:3"),
                    Record.Choice("Leave"), Record.Next("1:2"), Record.Last("1:4"))
                .Switch("1:2", Command.Line("yes"))
                .Switch("1:3", Command.Line("no"))
                .Switch("1:4", Command.Line("last"));
            stage.Enter().Do("1:1");
        }
    }
}
