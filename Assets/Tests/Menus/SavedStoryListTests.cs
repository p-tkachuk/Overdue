using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>
    /// Those that the game has made by itself, in the list of the saved games (section 4 of the spec).
    /// </summary>
    public sealed class SavedStoryListTests
    {
        private SavedGamesStage stage;

        [SetUp]
        public void SetUp() => stage = new SavedGamesStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        // Of a day of January 2001, at noon by the clock on the wall.
        private static byte[] Story(int day, string comment = "The Yard|Party: Tam(7)", int seconds = 0) =>
            FlowSaves.FileOfStory("map hall", comment, SavedGamesStage.Day(day).ToUniversalTime(), seconds);

        [Test]
        public void ItSaysWhatTheSaveSays()
        {
            // Copied since, so the file is of another day.
            stage.Ours("somebody/newsave3B9ACA00.sav", Story(3, "The Yard|Behind|Party: Tam(7)", 90), 9);

            SavedGame game = stage.Games.All().Single();

            Assert.That((game.Name, game.Slot, game.File),
                Is.EqualTo(("newsave3B9ACA00", (int?)null, "newsave3B9ACA00.sav")));
            Assert.That((game.Comment, game.Played), Is.EqualTo(("The Yard|Behind|Party: Tam(7)", 90000L)));
            Assert.That(game.Written, Is.EqualTo(SavedGamesStage.Day(3)));
            Assert.That(game.Written.Kind, Is.Not.EqualTo(DateTimeKind.Utc));
            Assert.That(stage.Games.PictureOf(game), Is.Null);
        }

        [Test]
        public void NoneHasAPicture()
        {
            stage.Ours("somebody/newsave00000000.sav", Story(1), 1);
            foreach (string picture in new[] { "anoxsaveshot", "anoxsaveshot0", "anoxsaveshot00000000" })
            {
                stage.Ours($"somebody/photos/{picture}.tga", new byte[] { 5 }, 1);
            }

            Assert.That(stage.Games.PictureOf(stage.Games.All().Single()), Is.Null);
        }

        [Test]
        public void TheyStandAmongTheOthersByTheTimeThatTheyTell()
        {
            stage.Ours("somebody/anoxsave1.sav", FlowSaves.FileOf("yard", "a"), 4);
            stage.Ours("somebody/newsave00000001.sav", Story(5), 1);
            stage.TheGames("somebody/anoxsave2.sav", FlowSaves.FileOf("yard", "b"), 2);
            stage.TheGames("somebody/newsave00000002.sav", Story(3), 9);
            stage.TheGames("somebody/newsave00000003.sav", Story(1), 8);

            Assert.That(stage.Games.All().Select(game => game.Name), Is.EqualTo(new[]
            {
                "newsave00000001", "1", "newsave00000002", "2", "newsave00000003",
            }));
        }

        [Test]
        public void OfTwoWithTheSameNameOnlyOursCounts()
        {
            stage.TheGames("somebody/NEWSAVE0000000a.sav", Story(1, "the game's"), 1);
            stage.Ours("somebody/newsave0000000A.sav", Story(2, "ours"), 2);

            Assert.That(stage.Games.All().Single().Comment, Is.EqualTo("ours"));
        }

        [Test]
        public void ANameCountsInAnyCase()
        {
            stage.TheGames("somebody/NewSave0000000a.SAV", Story(1), 1);

            SavedGame game = stage.Games.All().Single();

            Assert.That((game.Name, game.File), Is.EqualTo(("NewSave0000000a", "NewSave0000000a.SAV")));
        }

        [TestCase("somebody/newsave.sav")]
        [TestCase("somebody/newsave1.sav")]
        [TestCase("somebody/newsave000000001.sav")]
        [TestCase("somebody/newsave0000000G.sav")]
        [TestCase("somebody/newsave00000001.sav.old")]
        [TestCase("somebody/bk_newsave00000001.sav")]
        [TestCase("else/newsave00000001.sav")]
        public void OtherFilesAreNotEvenRead(string path)
        {
            stage.Ours(path, Story(1), 1);
            stage.TheGames(path, Story(1), 1);

            Assert.That(stage.Games.All(), Is.Empty);
            Assert.That(stage.Saves.Reads, Is.Zero);
        }

        [Test]
        public void EachIsReadOnce()
        {
            stage.Ours("somebody/newsave00000001.sav", Story(1), 1);
            stage.Games.All();
            stage.Games.All();

            Assert.That(stage.Saves.Reads, Is.EqualTo(1));
        }
    }
}
