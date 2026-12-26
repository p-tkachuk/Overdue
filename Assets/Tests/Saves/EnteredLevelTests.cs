using System;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The blocks of a level that comes from no save, but for those of its entities.</summary>
    internal sealed class EnteredLevelTests : EnteredTestBase
    {
        private const uint PARTY = 1242942782;

        [Test]
        public void AllBlocksOfALevelAreMadeInTheirOrder()
        {
            UnpackedSave written = Written(new SavedMap().With("classname", "crate"), level => level.Music = "mp3/sea.mp3");

            Assert.That(written.Blocks.Select(one => (one.Module, one.Kind)), Is.EqualTo(new (uint, uint)[]
            {
                (ENGINE, 0), (ENGINE, 1), (GAME, 6), (GAME, 11), (GAME, 2), (GAME, 0), (GAME, 1), (GAME, 1), (WALKS, 1), (GAME, 1),
                (GAME, 1), (GAME, 1), (GAME, 1), (GAME, 3), (GAME, 8), (GAME, 10), (MUSIC, 0), (WALKS, 0),
                (PARTY, 654324), (PARTY, 654321), (PARTY, 654323), (PARTY, 654326), (PARTY, 654326), (PARTY, 654326), (PARTY, 654326),
                (PARTY, 654326), (PARTY, 654326), (PARTY, 654326), (PARTY, 654326), (PARTY, 654326),
                (WINDOWS, 1), (WINDOWS, 9), (WINDOWS, 10), (WINDOWS, 5), (WINDOWS, 7), (WINDOWS, 12), (WINDOWS, 11), (VIEW, 0), (VIEW, 1),
            }));
        }

        [Test]
        public void NoKindsHaveSomethingToDoWhenTheyMeet() =>
            Assert.That(Written(new SavedMap()).Find(GAME, 8).Bytes, Is.EqualTo(new byte[4]));

        [Test]
        public void WhatTheStoryHasOfTheirMeetingsStaysAndNothingIsAdded()
        {
            byte[] pairs = Enumerable.Range(1, 1200).Select(one => (byte)one).ToArray();
            var story = new Story();
            story.Unread.Add(WrittenSave.Block(GAME, 8, new byte[] { 2, 0, 0, 0 }));
            story.Unread.Add(WrittenSave.Block(GAME, 9, pairs));

            UnpackedSave written = Written(Enter(new SavedMap()), story, "A comment");

            Assert.That(written.Blocks.Where(one => one.Module == GAME && one.Kind is 8 or 9).Select(one => one.Bytes),
                Is.EqualTo(new[] { new byte[] { 2, 0, 0, 0 }, pairs }));
        }

        [Test]
        public void WithoutMusicThereIsNoBlockOfIt() =>
            Assert.That(Written(new SavedMap()).Blocks.Where(one => one.Module == MUSIC), Is.Empty);

        [Test]
        public void TheStorysBlocksAreThere()
        {
            var story = new Story { Played = 77 };
            story.Unread.Add(WrittenSave.Block(PARTY, 654322, new byte[] { 8 }));

            UnpackedSave written = Written(Enter(new SavedMap()), story, "A comment");

            Assert.That((written.Played, written.Comment), Is.EqualTo((77, "A comment")));
            Assert.That(written.Find(PARTY, 654322).Bytes, Is.EqualTo(new byte[] { 8 }));
        }

        [Test]
        public void NothingIsKeptAndItCanBeWrittenAgain()
        {
            Level level = Enter(new SavedMap().With("classname", "character"));
            ISaves saves = SavesUnderTest.Create(Parts);

            byte[] first = saves.Write(new Story(), level, "Once");
            Assert.That((level.Unread.Count, level.Entities.Count, level.Entities.All(one => one.Unread == null)),
                Is.EqualTo((0, 3, true)));

            Assert.That(new UnpackedSave(saves.Write(new Story(), level, "Once")).Bytes, Is.EqualTo(new UnpackedSave(first).Bytes));
        }

        [Test]
        public void ItCanBeReadAgain()
        {
            SavedMap map = new SavedMap().With("classname", "crate", "targetname", "box");
            Level level = Enter(map);
            level.Leader.PutAt(PLACE, new Vector3(0f, 45f, 0f));
            level.Music = "mp3/sea.mp3";

            ISave save = SavesUnderTest.Create(Parts).Read(SavesUnderTest.Create(Parts).Write(new Story(), level, "New"));
            Level again = save.Level(map);

            Assert.That((save.MapName, again.Ticks, again.Music), Is.EqualTo(("harbour", 500L, "mp3/sea.mp3")));
            Assert.That((again.Leader.Number, again.Leader.Place, again.Leader.Angles.Y), Is.EqualTo((1, PLACE, 45f)));
            Assert.That((again.Find(2).Kind.Name, Word(again.Find(2), "targetname")), Is.EqualTo(("crate", "box")));
        }

        [TestCase(500, 49650)]
        [TestCase(4, 50)]
        [TestCase(3, 0)]
        public void TheFirstBlockHasTheNameTwiceAndTheClock(int ticks, int clock)
        {
            byte[] block = Written(Enter(new SavedMap(), ticks)).Find(ENGINE, 0).Bytes;

            byte[] name = WrittenSave.Text("harbour");
            Assert.That(block.Take(22), Is.EqualTo(name.Concat(name)));
            var state = new UnpackedSave.SavedNumbers(block.Skip(22).ToArray());
            Assert.That(state.Bytes.Length, Is.EqualTo(281972));
            Assert.That(new[] { 0, 4, 1068, 1112, 281948, 281952 }.Select(state.Whole), Is.EqualTo(new[] { 1, 1, clock, 1, 1, 1 }));
            Assert.That(Enumerable.Range(2, 1372 / 4 - 2).Where(at => state.Whole(at * 4) != 0).Select(at => at * 4),
                Is.EqualTo(clock == 0 ? new[] { 1112 } : new[] { 1068, 1112 }));
        }

        [Test]
        public void EveryLampThatCanBeSwitchedIsLitOrOut()
        {
            SavedMap map = new SavedMap().With("classname", "light", "targetname", "a", "style", "33")
                .With("classname", "light", "targetname", "b", "style", "40").With("classname", "light", "targetname", "c", "style", "32");

            UnpackedSave written = Written(map, level => level.Lights.Out.Add(40));

            Assert.That((written.Field(1031 + 32), written.Field(1031 + 33), written.Field(1031 + 40)), Is.EqualTo(("m", "m", "a")));
        }

        [Test]
        public void TheTimeAndTheNamesAreInOneBlock()
        {
            UnpackedSave.SavedNumbers block = Written(new SavedMap("message", "At the harbour")).Find(GAME, 3);

            Assert.That((block.Bytes.Length, block.Whole(0), block.Float(4), block.Text(8), block.Text(264), block.Whole(520)),
                Is.EqualTo((524, 500, 50f, "At the harbour", "harbour", 1)));
        }

        [Test]
        public void WithoutAMessageTheLevelIsCalledLikeTheMap() =>
            Assert.That(Written(new SavedMap()).Find(GAME, 3).Text(8), Is.EqualTo("harbour"));

        [Test]
        public void TheMapHasItsNumber()
        {
            SavedMap map = new SavedMap().With("classname", "crate", "message", "Caf\u00e9");

            Assert.That(Written(map).Find(GAME, 6).Whole(0), Is.EqualTo(WrittenSave.ChecksumOf(map.ThingsText)));
        }

        [Test]
        public void AboutTheLeaderAllIsWritten()
        {
            UnpackedSave.SavedNumbers block = Written(
                new SavedMap(), level => level.Leader.Velocity = new Vector3(8f, 0f, -1f)).Find(GAME, 2);

            Assert.That(block.Bytes.Length, Is.EqualTo(724));
            Assert.That((block.Whole(0), block.Whole(72), block.Whole(76), block.Float(84), block.Float(92), block.Float(104)),
                Is.EqualTo((128, 2, 1, 90f, 90f, 90f)));
            Assert.That(Enumerable.Range(70, 11).Select(at => (int)block.Short(at * 2)),
                Is.EqualTo(new[] { 4, 800, 1600, 2400, 64, 0, -8, 800, 0, 16384, 0 }));
        }

        [Test]
        public void TheScenesOfAnEnteredLevelAreWritten() =>
            Assert.That(Written(new SavedMap(), level => level.AmbientScenes.Add("rain")).Find(WINDOWS, 5).Bytes,
                Is.EqualTo(StoryBlocks.Scenes("rain").Item3));

        [Test]
        public void WhatTheKeysDoIsWritten()
        {
            Parts.Keys.Lines[(0, 3)] = "jump";
            Parts.Keys.InUse = 2;

            byte[] block = Written(new SavedMap()).Find(ENGINE, 1).Bytes;

            Assert.That((block.Length, (int)block[3], Encoding.ASCII.GetString(block, 8, 4), BitConverter.ToInt32(block, block.Length - 4)),
                Is.EqualTo((1024 + 8 + 4, 1, "jump", 2)));
        }

        [Test]
        public void WhatCanHappenComesFromTheCopy()
        {
            byte[] wanted = BitConverter.GetBytes(3).Concat(new[] { "none", "INVALID_none", "gate", "THINK_shut", "gate", "USE_open" }
                .SelectMany(WrittenSave.Text)).ToArray();

            Assert.That(Written(new SavedMap()).Find(GAME, 11).Bytes, Is.EqualTo(wanted));
        }
    }
}
