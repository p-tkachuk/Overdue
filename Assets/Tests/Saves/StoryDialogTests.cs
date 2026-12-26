using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The texts and the arrays of the dialogs, and what of them is open.</summary>
    internal sealed class StoryDialogTests : StoryTestBase
    {
        [Test]
        public void TextsAreReadInTheOrderOfTheFile()
        {
            Variables read = Read(
                StoryBlocks.Text("weather$", "Rain,\nand \"wind\""), StoryBlocks.Text("@who$", ""),
                StoryBlocks.Text("Bay$", "Caf\u00e9")).Variables;

            Assert.That(read.Texts.Select(one => (one.Key, one.Value)),
                Is.EqualTo(new[] { ("weather$", "Rain,\nand \"wind\""), ("@who$", ""), ("Bay$", "Caf\u00e9") }));
        }

        [Test]
        public void EachTextIsABlockOfItsNameAndTheTextWithAZero()
        {
            UnpackedSave written = Write(story =>
            {
                story.Variables.Set("weather$", "Rain");
                story.Variables.Set("gone$", "x");
                story.Variables.Set("Bay$", "Caf\u00e9");
                story.Variables.Set("empty$", "");
                story.Variables.Set("gone$", null);
            });

            Assert.That(Of(written, DIALOGS, 3), Is.EqualTo(BytesOf(
                StoryBlocks.Text("weather$", "Rain"), StoryBlocks.Text("empty$", ""), StoryBlocks.Text("Bay$", "Caf\u00e9"))));
        }

        [Test]
        public void ALongNameOfATextDoesNotReachIntoTheText()
        {
            string name = "the_harbour_mill_and_all_that_lies_behind_it$";
            byte[] block = Of(Write(story => story.Variables.Set(name, "x")), DIALOGS, 3).Single();

            Assert.That(block.Take(38), Is.EqualTo(StoryBlocks.Name(name.Substring(0, 38)).Take(38)));
            Assert.That(block[39], Is.Zero);
            Assert.That(block.Skip(40), Is.EqualTo(StoryBlocks.Text("", "x").Item3.Skip(40)));
        }

        [Test]
        public void TextsOfTheLevelAreWrittenInTheirPlace()
        {
            UnpackedSave written = Write(story =>
            {
                story.Variables.Set("weather$", "Rain");
                story.Variables.Set("@who$", "Ann");
            });

            Assert.That(Of(written, DIALOGS, 3),
                Is.EqualTo(BytesOf(StoryBlocks.Text("weather$", "Rain"), StoryBlocks.Text("@who$", "Ann"))));
        }

        [Test]
        public void WindowsWithoutTheirTimesAreThere() =>
            Assert.That(Read(StoryBlocks.Windows((3, 7))).Open.Windows[3].Number, Is.EqualTo(7));

        [Test]
        public void LettersOfASceneAreKept() =>
            Assert.That(Of(Write(new Story(), SaveOf(StoryBlocks.Scenes("caf\u00e9"))), DIALOGS, 5),
                Is.EqualTo(BytesOf(StoryBlocks.Scenes("caf\u00e9"))));

        [Test]
        public void ALongTextIsKeptWhole()
        {
            string text = new string('w', 5000);

            Assert.That(Read(StoryBlocks.Text("tale$", text)).Variables.Text("tale$"), Is.EqualTo(text));
            Assert.That(Of(Write(story => story.Variables.Set("tale$", text)), DIALOGS, 3),
                Is.EqualTo(BytesOf(StoryBlocks.Text("tale$", text))));
        }

        [Test]
        public void TheArraysStandOneBehindTheOther()
        {
            Variables read = Read(
                StoryBlocks.LongArrays((0, 1f), (9999, 2f), (10000, 3f), (39999, 0.1f)),
                StoryBlocks.ShortArrays((1, 5f), (256, 6f), (5631, -7f))).Variables;

            Assert.That((read.Array('A')[0], read.Array('A')[9999], read.Array('B')[0]), Is.EqualTo((1f, 2f, 3f)));
            Assert.That(read.Array('D')[9999], Is.EqualTo(0.1f));
            Assert.That((read.Array('E')[1], read.Array('F')[0], read.Array('Z')[255]), Is.EqualTo((5f, 6f, -7f)));
            Assert.That("ABCDEFGHIJKLMNOPQRSTUVWXYZ".Sum(letter => read.Array(letter).Count(one => one != 0f)), Is.EqualTo(7));
        }

        [Test]
        public void TheArraysAreWrittenWhole()
        {
            UnpackedSave written = Write(story =>
            {
                story.Variables.Array('A')[1] = 1f;
                story.Variables.Array('C')[9999] = 0.3f;
                story.Variables.Array('E')[0] = 4f;
                story.Variables.Array('Z')[255] = 5f;
            });

            Assert.That(Of(written, DIALOGS, 9), Is.EqualTo(BytesOf(StoryBlocks.LongArrays((1, 1f), (29999, 0.3f)))));
            Assert.That(Of(written, DIALOGS, 10), Is.EqualTo(BytesOf(StoryBlocks.ShortArrays((0, 4f), (5631, 5f)))));
        }

        [Test]
        public void WindowsAreReadWithTheirPlacesAndTimes()
        {
            OpenDialogs open = Read(
                StoryBlocks.Windows((0, 120100), (2, 90007), (39, 5)), StoryBlocks.Opened((0, 1000), (2, 77), (39, 3000000))).Open;

            Assert.That(
                open.Windows.Select((one, place) => (place, one.Number, one.Opened)).Where(one => one.Number != 0 || one.Opened != 0),
                Is.EqualTo(new[] { (0, 120100, 1000L), (2, 90007, 77L), (39, 5, 3000000L) }));
        }

        [Test]
        public void WindowsAreWrittenByTheirPlaces()
        {
            UnpackedSave written = Write(story =>
            {
                story.Open.Put(1, new OpenWindow(120100, 1000));
                story.Open.Put(3, new OpenWindow(7, 8));
                story.Open.Put(39, new OpenWindow(90007, 3000000));
                story.Open.Put(3, default);
            });

            Assert.That(Of(written, DIALOGS, 7), Is.EqualTo(BytesOf(StoryBlocks.Windows((1, 120100), (39, 90007)))));
            Assert.That(Of(written, DIALOGS, 12), Is.EqualTo(BytesOf(StoryBlocks.Opened((1, 1000), (39, 3000000)))));
        }

        [Test]
        public void TheTimeAtWhichTheLevelWasEnteredIsKept()
        {
            Assert.That(Read(StoryBlocks.Entered(70500)).Open.LevelEntered, Is.EqualTo(70500));
            Assert.That(Of(Write(story => story.Open.LevelEntered = 70500), DIALOGS, 11),
                Is.EqualTo(new[] { BitConverter.GetBytes(70500) }));
        }

        [Test]
        public void TheOpenFilesKeepTheirOrder()
        {
            (uint, uint, byte[])[] files =
            {
                StoryBlocks.File("../battle/crab"), StoryBlocks.File("Mill_two"), StoryBlocks.File("harbour"),
            };

            Story story = Read(files);

            Assert.That(story.Open.Files, Is.EqualTo(new[] { "../battle/crab", "Mill_two", "harbour" }));
            Assert.That(Of(Write(story), DIALOGS, 13), Is.EqualTo(BytesOf(files)));
        }

        [Test]
        public void TheScenesBesideTheGameAreTheLevels()
        {
            WrittenSave save = SaveOf(StoryBlocks.Scenes("rain", "Gulls_2.x"));

            Assert.That(Read(save).Level(MAP).AmbientScenes, Is.EqualTo(new[] { "rain", "Gulls_2.x" }));
            Assert.That(Of(Write(new Story(), save), DIALOGS, 5), Is.EqualTo(BytesOf(StoryBlocks.Scenes("rain", "Gulls_2.x"))));
        }

        [Test]
        public void OnlyTheScenesThatPlayNowAreWritten()
        {
            ISaves saves = SavesUnderTest.Create(Parts);
            ISave read = saves.Read(SaveOf(StoryBlocks.Scenes("rain", "gulls")).File());
            Level level = read.Level(MAP);
            level.AmbientScenes.Remove("rain");
            level.AmbientScenes.Insert(0, "waves");

            var written = new UnpackedSave(saves.Write(read.Story(), level, "At sea"));

            Assert.That(Of(written, DIALOGS, 5), Is.EqualTo(BytesOf(StoryBlocks.Scenes("waves", "gulls"))));
            Assert.That(read.Level(MAP).AmbientScenes, Is.EqualTo(new[] { "rain", "gulls" }));
        }
    }
}
