using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The story's blocks as a whole: which are read, which stay, which are always there, and what is broken.</summary>
    internal sealed class StoryBlockTests : StoryTestBase
    {
        private static readonly (uint, uint, byte[])[] READ =
        {
            StoryBlocks.Gone("8c5f77a \"!\" \"!\" 12 -340 5"), StoryBlocks.File("harbour"), StoryBlocks.Numbers(("mill", 2f)),
            StoryBlocks.LongArrays((3, 1f)), StoryBlocks.ShortArrays((4, 1f)), StoryBlocks.Text("Bay$", "x"),
            StoryBlocks.Windows((0, 120100)), StoryBlocks.Opened((0, 1000)), StoryBlocks.Entered(500), StoryBlocks.Scenes("rain"),
            PartyBlocks.Box(5), PartyBlocks.PartyOf(new[] { PartyBlocks.Member("Bo") }, new byte[0][], "Bo"),
            PartyBlocks.Shops(1, 0, "Chandler", (byte)0, 0), PartyBlocks.Waiting((byte)1, (byte)1, "2 Anna 1 2 3", "Anna"),
            StoryBlocks.Pairs(("crab", "gull", "1:2"))[0], StoryBlocks.Pairs(("crab", "gull", "1:2"))[1],
        };

        private static readonly (uint, uint, byte[])[] KEPT =
        {
            (PARTY, 654322, new byte[] { 1, 2 }),
            (PARTY, 99, new byte[] { 3 }), (DIALOGS, 99, new byte[] { 5 }), (1500798241, 1, new byte[] { 4 }),
        };

        [Test]
        public void WhatIsReadIsNoLongerKeptAsBytes() =>
            Assert.That(Read(READ.Concat(KEPT).ToArray()).Unread,
                Is.EqualTo(KEPT.Select(one => WrittenSave.Block(one.Item1, one.Item2, one.Item3))));

        [Test]
        public void ASaveWithoutTheseBlocksHasAStoryWithoutThem()
        {
            Story story = Read(Array.Empty<(uint, uint, byte[])>());

            Assert.That((story.Variables.Numbers.Count, story.Variables.Texts.Count), Is.EqualTo((0, 0)));
            Assert.That((story.Open.Files.Count, story.Gone.All.Count, story.Unread.Count), Is.EqualTo((0, 0, 0)));
            Assert.That(
                (story.Party.Everybody.Count(), story.Party.Leader, story.Worth.Name, story.Worth.Experience, story.Shops.All.Count),
                Is.EqualTo((0, (Member)null, (string)null, 1000f, 0)));
            Assert.That((story.Variables.Array('D').Length, story.Open.Windows.Count(one => one.Number != 0), story.Open.LevelEntered),
                Is.EqualTo((10000, 0, 0L)));
        }

        [Test]
        public void AStoryThatBeganHereHasTheBlocksThatEverySaveHas()
        {
            UnpackedSave written = Write(new Story());

            Assert.That(written.Blocks.Where(one => one.Module == DIALOGS).Select(one => one.Kind),
                Is.EqualTo(new uint[] { 1, 9, 10, 5, 7, 12, 11 }));
            Assert.That(written.Blocks.Where(one => one.Module == DIALOGS).Select(one => one.Bytes),
                Is.EqualTo(StoryBlocks.OfNothing().Select(one => one.Bytes)));
            Assert.That(Whole(written.Blocks.Where(one => one.Module == PARTY)), Is.EqualTo(Whole(PartyBlocks.OfNothing())));
            Assert.That(Of(written, GAME, 7), Is.Empty);
        }

        [Test]
        public void AllBlocksOfAStoryStandInTheOrderOfAFile()
        {
            UnpackedSave written = WriteAgain(PartyBlocks.Worth("Harbour", 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f)
                .Concat(KEPT).Concat(READ.Reverse()).Append(StoryBlocks.Text("Fog$", "y")).ToArray());

            Assert.That(written.Blocks.Where(one => one.Module is DIALOGS or PARTY or 1500798241 || one is (GAME, 7 or 8 or 9, _))
                .Where(one => one is not (PARTY, 654326, _) || one.Bytes[0] is 1 or 9)
                .Select(one => (one.Module, one.Kind)), Is.EqualTo(new (uint, uint)[]
                {
                    (GAME, 7), (GAME, 8), (GAME, 9), (PARTY, 654324), (PARTY, 654321), (PARTY, 654323), (PARTY, 654325),
                    (PARTY, 654326), (PARTY, 654326), (PARTY, 99), (PARTY, 654322), (DIALOGS, 13), (DIALOGS, 1),
                    (DIALOGS, 9), (DIALOGS, 10), (DIALOGS, 3), (DIALOGS, 3), (DIALOGS, 5), (DIALOGS, 7), (DIALOGS, 12), (DIALOGS, 11),
                    (DIALOGS, 99), (1500798241, 1),
                }));
        }

        [Test]
        public void WhatTheSaveOfTheLevelHadIsNotInAnotherStory()
        {
            UnpackedSave written = Write(new Story(), SaveOf(READ));

            Assert.That((Of(written, GAME, 7).Count(), Of(written, DIALOGS, 13).Count()), Is.EqualTo((0, 0)));
            Assert.That(Of(written, DIALOGS, 1).Single(), Is.Empty);
            Assert.That(Whole(written.Blocks.Where(one => one.Module == PARTY)), Is.EqualTo(Whole(PartyBlocks.OfNothing())));
        }

        [Test]
        public void EachStoryOfASaveIsANewOne()
        {
            ISave save = Read(SaveOf(READ));
            Story story = save.Story();
            Change(story);

            Story again = save.Story();

            Assert.That((again.Variables.Number("mill"), again.Variables.Text("Bay$")), Is.EqualTo((2.0, "x")));
            Assert.That((again.Variables.Array('A')[3], again.Variables.Array('E')[4]), Is.EqualTo((1f, 1f)));
            Assert.That((again.Open.Windows[0].Number, again.Open.Files.Single(), again.Open.LevelEntered, again.Gone.All.Single().Map),
                Is.EqualTo((120100, "harbour", 500L, 0x8c5f77au)));
        }

        [Test]
        public void WritingChangesNothingInTheStory()
        {
            Story story = Read(READ);
            story.Variables.Set("fine", 1.0 / 3.0);
            story.Gone.All.Add(new GoneThings(5, new Vector3(0.25f, 0f, 0f)));

            byte[] first = Write(story).Bytes;

            Assert.That((story.Variables.Number("fine"), story.Gone.All.Last().Place.X), Is.EqualTo((1.0 / 3.0, 0.25f)));
            Assert.That(story.Unread, Is.Empty);
            Assert.That(Write(story).Bytes, Is.EqualTo(first));
        }

        [TestCase(1u, 43)]
        [TestCase(1u, 45)]
        [TestCase(3u, 40)]
        [TestCase(3u, 43)]
        [TestCase(7u, 156)]
        [TestCase(7u, 164)]
        [TestCase(9u, 159996)]
        [TestCase(10u, 22532)]
        [TestCase(11u, 3)]
        [TestCase(11u, 8)]
        [TestCase(12u, 0)]
        [TestCase(13u, 3)]
        public void ABlockOfAnotherSizeIsNoSave(uint kind, int size) => IsNoSave((DIALOGS, kind, new byte[size]));

        [TestCase(-1)]
        [TestCase(4)]
        [TestCase(6)]
        [TestCase(int.MaxValue)]
        public void ATextWithAnotherLengthThanItSaysIsNoSave(int length)
        {
            byte[] counted = BitConverter.GetBytes(length).Concat(new byte[] { 65, 66, 67, 68, 0 }).ToArray();
            IsNoSave((DIALOGS, 13, counted));
            IsNoSave((DIALOGS, 3, StoryBlocks.Name("Bay$").Concat(counted).ToArray()));
        }

        [TestCase("")]
        [TestCase("8c5f77a")]
        [TestCase("8c5f77a \"!\" \"!\" 12 -340")]
        [TestCase("8c5f77a \"!\" \"!\" 12 -340 five")]
        [TestCase("8c5f77a \"!\" \"!\" 12 -340 5 7")]
        [TestCase("harbour \"!\" \"!\" 12 -340 5")]
        [TestCase("8c5f77a \"two crabs 0 0 0")]
        public void ARowOfWhatIsGoneThatSaysSomethingElseIsNoSave(string row) => IsNoSave(StoryBlocks.Gone(row));

        private static IEnumerable<byte[]> Whole(IEnumerable<(uint Module, uint Kind, byte[] Bytes)> blocks) =>
            blocks.Select(one => WrittenSave.Block(one.Module, one.Kind, one.Bytes));

        private static void Change(Story story)
        {
            story.Variables.Set("mill", 9);
            story.Variables.Set("Bay$", null);
            story.Variables.Array('A')[3] = 9f;
            story.Variables.Array('E')[4] = 9f;
            story.Open.Put(0, default);
            story.Open.Files.Clear();
            story.Open.LevelEntered = 9;
            story.Gone.All.Clear();
        }

        private void IsNoSave((uint, uint, byte[]) block)
        {
            IEnumerable<(uint, uint, byte[])> blocks = new[] { block };
            Assert.Throws<InvalidDataException>(() => SavesUnderTest.Create(Parts).Read(SaveOf(blocks.ToArray()).File()));
        }
    }
}
