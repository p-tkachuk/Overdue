using System.IO;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>When the player may save, and what is written (section 7 of the spec).</summary>
    public sealed class SaveTests
    {
        private const string FILE = "save/somebody/anoxsave7.sav";
        private const string PICTURE = "save/somebody/photos/anoxsaveshot7.tga";

        private static readonly byte[] SHOT = { 4, 5, 6 };

        [Test]
        public void ThePlayerMaySave()
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("anox_game_difficulty", 1);

            Assert.That(stage.Flow.WhyNotSave(), Is.EqualTo(SaveHindrance.None));
        }

        [Test]
        public void WithoutAGameThereIsNothingToSave()
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("anox_no_save", 1);
            stage.Numbers.Set("anox_game_not_in_progress", 1);
            using var without = new FlowStage(null);

            Assert.That(stage.Flow.WhyNotSave(), Is.EqualTo(SaveHindrance.NoGame));
            Assert.That(without.Flow.WhyNotSave(), Is.EqualTo(SaveHindrance.NoGame));

            stage.Numbers.Set("anox_game_not_in_progress", 0);
            stage.Flow.Leave();
            Assert.That(stage.Flow.WhyNotSave(), Is.EqualTo(SaveHindrance.NoGame));
        }

        [TestCase(Holder.Talk)]
        [TestCase(Holder.Battle)]
        [TestCase(Holder.Scene)]
        public void WhoeverHasTheLeaderForbidsIt(Holder holder)
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("anox_no_save", 1);
            stage.Holds.Take(holder, Things.Leader);

            Assert.That(stage.Flow.WhyNotSave(), Is.EqualTo(SaveHindrance.LeaderHeld));
        }

        [TestCase("0", 1)]
        [TestCase("1", 2)]
        public void TheDialogsForbidIt(string anywhere, int number)
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("anox_game_difficulty", 3);
            stage.Numbers.Set("anox_no_save", number);
            stage.Settings["u_savealways"] = anywhere;

            Assert.That(stage.Flow.WhyNotSave(), Is.EqualTo(SaveHindrance.Forbidden));
        }

        [TestCase(1, 0, "0", SaveHindrance.None)]
        [TestCase(2, 0, "0", SaveHindrance.WrongPlace)]
        [TestCase(3, 1, "0", SaveHindrance.None)]
        [TestCase(3, 0, "1", SaveHindrance.None)]
        public void ExceptInAnEasyGameThePlaceCounts(
            int difficulty, int isAtPlace, string anywhere, SaveHindrance answer)
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("anox_game_difficulty", difficulty);
            stage.Numbers.Set("anox_using_timeminder", isAtPlace);
            stage.Settings["u_savealways"] = anywhere;

            Assert.That(stage.Flow.WhyNotSave(), Is.EqualTo(answer));
            Assert.That(stage.Numbers.Number("anox_using_timeminder"), Is.EqualTo(isAtPlace));
        }

        [TestCase("The Yard", "Behind the house", "The Yard\nBehind the house")]
        [TestCase("The Yard", "", "The Yard")]
        [TestCase(null, "Behind the house", "Behind the house")]
        [TestCase("", null, "yard")]
        public void TheGameIsWrittenWithTheNameOfItsMap(string title, string more, string comment)
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("mark", 3);
            stage.Numbers.Set("MapLoadDestination$", title);
            stage.Numbers.Set("MapSaveDesc$", more);

            Assert.That(stage.Flow.Save(7), Is.True);

            Assert.That(stage.Written(), Is.EqualTo(new[] { FILE }));
            Assert.That(stage.Read(FILE), Is.EqualTo(FlowSaves.FileOf("yard", comment, 3)));
        }

        [Test]
        public void ASlotIsWrittenAnewWithItsPicture()
        {
            using var stage = new FlowStage();
            stage.Flow.Save(7, new byte[] { 1 });
            stage.Numbers.Set("mark", 3);

            Assert.That(stage.Flow.Save(7, SHOT), Is.True);
            Assert.That(stage.Read(FILE), Is.EqualTo(FlowSaves.FileOf("yard", "yard", 3)));
            Assert.That(stage.Read(PICTURE), Is.EqualTo(SHOT));

            stage.Flow.Save(8, SHOT);
            stage.Flow.Save(7);
            Assert.That(stage.Written(), Is.EqualTo(new[]
            {
                FILE, "save/somebody/anoxsave8.sav", "save/somebody/photos/anoxsaveshot8.tga",
            }));
        }

        [TestCase(null)]
        [TestCase(new byte[] { 9 })]
        public void WhenItCannotBeWrittenTheOldOneIsStillThere(byte[] picture)
        {
            using var stage = new FlowStage();
            stage.Flow.Save(7, SHOT);
            byte[] old = stage.Read(FILE);
            stage.Numbers.Set("mark", 3);

            // As long as somebody reads it so, nothing can take its place, though one could write into it.
            using (new FileStream(stage.Place(FILE), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                Assert.That(stage.Flow.Save(7, picture), Is.False);
            }

            Assert.That(stage.Read(FILE), Is.EqualTo(old));
            Assert.That(stage.Read(PICTURE), Is.EqualTo(SHOT));
            Assert.That(stage.Written(), Is.EqualTo(new[] { FILE, PICTURE }));
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void WithoutAFolderNothingIsSaved()
        {
            using var stage = new FlowStage();
            stage.Write("save", SHOT);

            Assert.That(stage.Flow.Save(7), Is.False);

            Assert.That(stage.Written(), Is.EqualTo(new[] { "save" }));
        }

        [Test]
        public void ThePictureIsNotNeeded()
        {
            using var stage = new FlowStage();
            stage.Write("save/somebody/photos", SHOT);

            Assert.That(stage.Flow.Save(7, SHOT), Is.True);

            Assert.That(stage.Read(FILE), Is.EqualTo(FlowSaves.FileOf("yard", "yard")));
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [TestCase(0)]
        [TestCase(9999)]
        public void TheFirstAndTheLastSlotAreWritten(int slot)
        {
            using var stage = new FlowStage();

            Assert.That(stage.Flow.Save(slot), Is.True);

            Assert.That(stage.Written(), Is.EqualTo(new[] { $"save/somebody/anoxsave{slot}.sav" }));
        }

        [TestCase(-1)]
        [TestCase(10000)]
        public void OnlyASlotIsWritten(int slot)
        {
            using var stage = new FlowStage();

            Assert.That(stage.Flow.Save(slot), Is.False);

            Assert.That(stage.Written(), Is.Empty);
        }

        [Test]
        public void WithoutALevelNothingIsWritten()
        {
            using var stage = new FlowStage();
            stage.Flow.Leave();

            Assert.That(stage.Flow.Save(7), Is.False);

            Assert.That(stage.Written(), Is.Empty);
        }
    }
}
