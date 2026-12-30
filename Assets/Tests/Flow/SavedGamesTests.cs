using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Pictures;

namespace Overdue.Tests
{
    /// <summary>Which games are in the list, and what it says of them (section 1 of the spec).</summary>
    public sealed class SavedGamesTests
    {
        private const string NOT_READ = "nothing that anybody could read";

        private SavedGamesStage stage;

        [SetUp]
        public void Begin() => stage = new SavedGamesStage();

        [TearDown]
        public void End() => stage.Dispose();

        private static byte[] Save(string comment = "The Yard", int seconds = 0) =>
            FlowSaves.FileOf("yard", comment, seconds);

        private static byte[] Broken() => Overdue.Basics.GameText.ENCODING.GetBytes(NOT_READ);

        [Test]
        public void ItSaysWhatTheSaveSays()
        {
            stage.Ours("somebody/anoxsave7.sav", Save("The Yard\nBehind the house", 90), 3);

            SavedGame game = stage.Games.All().Single();

            Assert.That((game.Name, game.Slot, game.File), Is.EqualTo(("7", (int?)7, "anoxsave7.sav")));
            Assert.That((game.Comment, game.Played), Is.EqualTo(("The Yard\nBehind the house", 90000L)));
            Assert.That(game.Written, Is.EqualTo(SavedGamesStage.Day(3)));
        }

        [Test]
        public void BothFoldersTogetherTheLastWrittenFirst()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 4);
            stage.Ours("somebody/anoxsave12.sav", Save(), 2);
            stage.TheGames("somebody/anoxsave3.sav", Save(), 5);
            stage.TheGames("somebody/anoxsave0.sav", Save(), 1);
            stage.TheGames("somebody/anoxsave9999.sav", Save(), 9);

            Assert.That(stage.Slots(), Is.EqualTo(new[] { 9999, 3, 1, 12, 0 }));
            Assert.That(stage.In(3).Written, Is.EqualTo(SavedGamesStage.Day(5)));
        }

        [Test]
        public void OfTwoInTheSameSlotOnlyOursCounts()
        {
            stage.TheGames("somebody/anoxsave1.sav", Save("the game's"), 9);
            stage.Ours("somebody/anoxsave1.sav", Save("ours"), 2);
            stage.TheGames("somebody/anoxsave2.sav", Save("the game's"), 1);
            stage.Ours("somebody/anoxsave2.sav", Broken(), 3);

            SavedGame only = stage.Games.All().Single();

            Assert.That((only.Slot, only.Comment, only.Written), Is.EqualTo(((int?)1, "ours", SavedGamesStage.Day(2))));
        }

        [TestCase("somebody/quick.sav")]
        [TestCase("somebody/anoxsave.sav")]
        [TestCase("somebody/anoxsave3.sav.old")]
        [TestCase("somebody/bk_anoxsave3.sav")]
        [TestCase("somebody/anoxsave10000.sav")]
        [TestCase("somebody/anoxsave03.sav")]
        [TestCase("somebody/anoxsave-3.sav")]
        [TestCase("somebody/photos/anoxsave3.sav")]
        [TestCase("else/anoxsave3.sav")]
        [TestCase("global/anoxsave3.sav")]
        public void OtherFilesAreNotEvenRead(string path)
        {
            stage.Ours(path, Save(), 1);
            stage.TheGames(path, Save(), 1);

            Assert.That(stage.Games.All(), Is.Empty);
            Assert.That(stage.Saves.Reads, Is.Zero);
        }

        [Test]
        public void ANameCountsInAnyCase()
        {
            stage.TheGames("somebody/AnoxSave3.SAV", Save(), 1);

            SavedGame game = stage.Games.All().Single();

            Assert.That((game.Name, game.File), Is.EqualTo(("3", "AnoxSave3.SAV")));
        }

        [Test]
        public void OneInAnArchiveIsNoneOfTheUsers()
        {
            stage.Files.Archive["save/somebody/anoxsave3.sav"] = Save();

            Assert.That(stage.Games.All(), Is.Empty);
            Assert.That(stage.Log, Is.Empty);
        }

        [Test]
        public void ABrokenOneIsLeftOut()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/anoxsave2.sav", Broken(), 2);
            stage.TheGames("somebody/anoxsave3.sav", Broken(), 3);
            stage.TheGames("somebody/anoxsave4.sav", Save(), 4);

            Assert.That(stage.Slots(), Is.EqualTo(new[] { 4, 1 }));
            Assert.That(stage.Log, Has.Count.EqualTo(2));
        }

        [Test]
        public void OneThatSomebodyHasOpenComesLater()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/anoxsave2.sav", Save(), 2);
            stage.TheGames("somebody/anoxsave3.sav", Save(), 3);
            string theirs = Path.Combine(stage.Files.Folder, "save", "somebody", "anoxsave3.sav");

            using (new FileStream(
                stage.PlaceOfOurs("somebody/anoxsave2.sav"), FileMode.Open, FileAccess.Read, FileShare.None))
            using (new FileStream(theirs, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.That(stage.Slots(), Is.EqualTo(new[] { 1 }));
            }

            Assert.That(stage.Slots(), Is.EqualTo(new[] { 3, 2, 1 }));
        }

        [Test]
        public void WithoutAFolderThereAreNone()
        {
            Assert.That(stage.Games.All(), Is.Empty);
            Assert.That(stage.Log, Is.Empty);
        }

        [Test]
        public void EachUserHasHisOwn()
        {
            stage.Ours("somebody/anoxsave1.sav", Save("his"), 1);
            stage.TheGames("else/anoxsave1.sav", Save("the other's"), 1);
            stage.Ours("anoxsave1.sav", Save("nobody's"), 1);

            Assert.That(stage.In(1).Comment, Is.EqualTo("his"));
            stage.User = "else";
            Assert.That(stage.In(1).Comment, Is.EqualTo("the other's"));
            stage.User = null;
            Assert.That(stage.Games.All(), Is.Empty);
        }

        [Test]
        public void ItIsAsTheDiskIsNow()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.TheGames("somebody/anoxsave2.sav", Save(), 2);
            stage.Slots();

            stage.Ours("somebody/anoxsave3.sav", Save(), 3);
            File.Delete(stage.PlaceOfOurs("somebody/anoxsave1.sav"));
            Assert.That(stage.Slots(), Is.EqualTo(new[] { 3, 2 }));

            stage.Ours("somebody/anoxsave2.sav", Save("ours"), 4);
            Assert.That(stage.In(2).Comment, Is.EqualTo("ours"));

            File.Delete(stage.PlaceOfOurs("somebody/anoxsave2.sav"));
            Assert.That(stage.In(2).Comment, Is.EqualTo("The Yard"));
        }

        [Test]
        public void AListThatWasGivenStaysAsItIs()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            var before = stage.Games.All();
            stage.Ours("somebody/anoxsave2.sav", Save(), 2);

            Assert.That(stage.Slots(), Is.EqualTo(new[] { 2, 1 }));
            Assert.That(before.Select(game => game.Slot), Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void OnlyWhatHasChangedIsReadAgain()
        {
            stage.Ours("somebody/anoxsave1.sav", Save("one"), 1);
            stage.TheGames("somebody/anoxsave2.sav", Save("two"), 2);
            stage.Ours("somebody/anoxsave3.sav", Broken(), 3);
            stage.Slots();
            Assert.That(stage.Saves.Reads, Is.EqualTo(3));

            stage.Slots();
            Assert.That((stage.Saves.Reads, stage.Log.Count), Is.EqualTo((3, 1)));

            // The same length and another time, and then the same time and another length.
            stage.Ours("somebody/anoxsave1.sav", Save("new"), 4);
            Assert.That(stage.In(1).Comment, Is.EqualTo("new"));
            stage.Ours("somebody/anoxsave1.sav", Save("newer"), 4);
            Assert.That(stage.In(1).Comment, Is.EqualTo("newer"));
            Assert.That(stage.Saves.Reads, Is.EqualTo(5));
        }

        [Test]
        public void ThePictureLiesBesideTheSave()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/photos/anoxsaveshot1.tga", new byte[] { 11 }, 1);
            stage.TheGames("somebody/anoxsave2.sav", Save(), 2);
            stage.TheGames("somebody/photos/anoxsaveshot2.tga", new byte[] { 12 }, 2);

            Assert.That(stage.WidthIn(1), Is.EqualTo(11));
            Assert.That(stage.WidthIn(2), Is.EqualTo(12));
        }

        [Test]
        public void APictureOfTheOtherFolderIsOfAnotherGame()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.TheGames("somebody/photos/anoxsaveshot1.tga", new byte[] { 11 }, 1);
            stage.TheGames("somebody/anoxsave2.sav", Save(), 2);
            stage.Ours("somebody/photos/anoxsaveshot2.tga", new byte[] { 12 }, 2);

            Assert.That(stage.WidthIn(1), Is.Null);
            Assert.That(stage.WidthIn(2), Is.Null);
        }

        [Test]
        public void ThereNeedNotBeAPicture()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/anoxsave2.sav", Save(), 2);
            stage.Ours("somebody/photos/anoxsaveshot2.tga", new byte[] { 0 }, 2);
            stage.TheGames("somebody/anoxsave3.sav", Save(), 3);

            Assert.That(new[] { 1, 2, 3 }.Select(slot => stage.WidthIn(slot)), Is.All.Null);
            Assert.That(stage.Log, Is.Not.Empty.And.All.Contains("anoxsaveshot2"), "only one is broken");
        }

        [Test]
        public void NobodyWaitsForAPicture()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/photos/anoxsaveshot1.tga", new byte[] { 11 }, 1);
            stage.Pictures.MayRead.Reset();

            SavedGame game = stage.In(1);
            Assert.That(stage.Games.PictureOf(game), Is.Null, "It is being read.");

            stage.Pictures.MayRead.Set();
            Picture read = SavedGamesStage.WaitForPicture(stage.Games, game);
            Assert.That(read.Width, Is.EqualTo(11));
            Assert.That(stage.Games.PictureOf(stage.In(1)), Is.SameAs(read), "nor when the list is made again");
            Assert.That(stage.Pictures.Reads, Is.EqualTo(1));
        }

        [Test]
        public void APictureIsReadAnewWithItsSaveAndWhenItWasNotThere()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/photos/anoxsaveshot1.tga", new byte[] { 11 }, 1);
            stage.Ours("somebody/anoxsave2.sav", Save(), 2);
            Assert.That((stage.WidthIn(1), stage.WidthIn(2)), Is.EqualTo(((int?)11, (int?)null)));

            stage.Ours("somebody/photos/anoxsaveshot1.tga", new byte[] { 21 }, 3);
            stage.Ours("somebody/anoxsave1.sav", Save(), 3);
            stage.Ours("somebody/photos/anoxsaveshot2.tga", new byte[] { 22 }, 3);
            Assert.That((stage.WidthIn(1), stage.WidthIn(2)), Is.EqualTo(((int?)21, (int?)22)));
        }

        // The save is written first, and a list can be made before its picture is there too.
        [Test]
        public void ThePictureOfTheSaveBeforeDoesNotStay()
        {
            stage.Ours("somebody/anoxsave1.sav", Save(), 1);
            stage.Ours("somebody/photos/anoxsaveshot1.tga", new byte[] { 11 }, 1);
            stage.Ours("somebody/anoxsave1.sav", Save(), 3);
            Assert.That(stage.WidthIn(1), Is.EqualTo(11));

            stage.Ours("somebody/photos/anoxsaveshot1.tga", new byte[] { 21 }, 3);
            Assert.That(stage.WidthIn(1), Is.EqualTo(21));
        }

        [Test]
        public void WhatIsSavedIsInTheListAndGoesOn()
        {
            using var flow = new FlowStage();
            var games = FlowUnderTest.CreateSavedGames(
                new FilesOnDisk(flow.Place("no game here")), flow.Saves, new PicturesOfOneByte(),
                new FlowSettings(flow.Settings, () => flow.User), flow.Place(""), flow.Log.Add);
            flow.Numbers.Set("mark", 8);
            DateTime before = DateTime.Now;
            flow.Save(5, new byte[] { 9 });

            SavedGame game = games.All().Single();

            Assert.That(game.Written, Is.EqualTo(before).Within(TimeSpan.FromMinutes(1)));
            Assert.That(SavedGamesStage.WaitForPicture(games, game).Width, Is.EqualTo(9));
            Assert.That(flow.Flow.Load(game.Name), Is.True);
            Assert.That(flow.Travel().Save.Played, Is.EqualTo(game.Played));
        }
    }
}
