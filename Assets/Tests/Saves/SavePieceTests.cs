using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Nothing of a file is lost, and each block goes to its owner.</summary>
    internal sealed class SavePieceTests : SaveTestBase
    {
        private const uint SCENES = 92939792, VIEW = 73834835, DIALOGS = 1253, PARTY = 1242942782;

        [Test]
        public void EachBlockGoesToItsOwner()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            var ofStory = new (uint, uint)[]
            {
                (WrittenSave.GAME, 7), (WrittenSave.GAME, 7), (WrittenSave.GAME, 8), (WrittenSave.GAME, 9),
                (PARTY, 654324), (DIALOGS, 13), (DIALOGS, 1), (123456, 0), (4000000000, 1),
            };
            var ofLevel = new (uint, uint)[]
            {
                (WrittenSave.ENGINE, 1), (WrittenSave.GAME, 0), (WrittenSave.GAME, 2), (WrittenSave.GAME, 10),
                (WrittenSave.GAME, 11), (WrittenSave.GAME, 5), (WrittenSave.MUSIC, 4), (SCENES, 0), (VIEW, 0), (VIEW, 1),
            };
            byte content = 0;
            List<byte[]> Add(IEnumerable<(uint Module, uint Kind)> kinds) => kinds.Select(one =>
            {
                byte[] bytes = Enumerable.Repeat(++content, content).ToArray();
                save.Behind.Add((one.Module, one.Kind, bytes));
                return WrittenSave.Block(one.Module, one.Kind, bytes);
            }).ToList();

            List<byte[]> storys = Add(ofStory);
            List<byte[]> levels = Add(ofLevel);
            ISave read = Read(save);

            Assert.That(read.Story().Unread, Is.EqualTo(storys));
            IList<byte[]> unread = read.Level(map).Unread;
            Assert.That(unread.Skip(unread.Count - levels.Count), Is.EqualTo(levels));
        }

        [Test]
        public void AllPiecesTogetherAreTheFile()
        {
            var map = new SavedMap().With("classname", "character");
            WrittenSave save = new WrittenSave(map).WithCorners(9).With(
                new WrittenEntity(2, "character").Walks((2, 4)), new WrittenEntity(5, "crate"));
            save.Before.Add((WrittenSave.GAME, 7, new byte[] { 1, 2, 3 }));
            save.Before.Add((WrittenSave.ENGINE, 1, new byte[40]));
            save.Behind.Add((DIALOGS, 9, new byte[0]));

            ISave read = Read(save);
            Level level = read.Level(map);
            IEnumerable<byte[]> pieces = read.Story().Unread.Concat(level.Unread)
                .Concat(level.Entities.SelectMany(one => BlocksIn(one.Unread)));

            Assert.That(pieces, Is.EquivalentTo(save.Blocks()));
        }

        [Test]
        public void AnEntityHasItsBlockAndThatAboutHowItWalks()
        {
            var map = new SavedMap();
            WrittenEntity walks = new WrittenEntity(2, "character").Walks((2, 4), (108, 77));
            WrittenEntity stands = new WrittenEntity(3, "crate").Whole(2200, 99);

            Level level = LevelOf(map, walks, stands);

            Assert.That(level.Find(2).Unread, Is.EqualTo(WrittenSave.Block(WrittenSave.GAME, 1, walks.Bytes)
                .Concat(WrittenSave.Block(WrittenSave.WALKS, 1, walks.Walk))));
            Assert.That(level.Find(3).Unread, Is.EqualTo(WrittenSave.Block(WrittenSave.GAME, 1, stands.Bytes)));
        }

        [Test]
        public void ABlockAboutWalkingThatFollowsNobodyIsTheLevels()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Behind.Add((WrittenSave.WALKS, 1, new byte[436]));

            Assert.That(Read(save).Level(map).Unread.Last(),
                Is.EqualTo(WrittenSave.Block(WrittenSave.WALKS, 1, new byte[436])));
        }

        [Test]
        public void WhatIsMadeIsNewEachTime()
        {
            var map = new SavedMap("rgb", "1 1 1").With("classname", "crate");
            var written = new WrittenSave(map).With(new WrittenEntity(2, "crate").At(1f, 2f, 3f));
            written.Behind.Add((WrittenSave.GAME, 7, new byte[] { 1 }));
            ISave save = Read(written);
            Story story = save.Story();
            Level level = save.Level(map);
            story.Played = 1;
            story.Unread.Clear();
            level.Unread.Clear();
            level.Ticks = 9;
            level.Remove(level.Find(2));

            Assert.That(save.Story().Played, Is.EqualTo(written.Played));
            Assert.That(save.Story().Unread, Has.Count.EqualTo(1));
            Level again = save.Level(map);
            Assert.That(again.Unread, Is.Not.Empty);
            Assert.That(again.Ticks, Is.EqualTo(written.Ticks));
            Assert.That(again.Entities, Has.Count.EqualTo(3));
            Assert.That(map.Things[0]["rgb"], Is.EqualTo("1 1 1"));
        }

        private static IEnumerable<byte[]> BlocksIn(byte[] piece)
        {
            for (int at = 0; at < piece.Length;)
            {
                int length = 12 + BitConverter.ToInt32(piece, at + 8);
                yield return piece.Skip(at).Take(length).ToArray();
                at += length;
            }
        }
    }
}
