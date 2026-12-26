using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The classes for whose meeting a dialog has named an entry, in the two blocks 1, 8 and 1, 9.</summary>
    internal sealed class PairsInSaveTests : EnteredTestBase
    {
        private static readonly (string, string, string)[] THREE =
        {
            ("Crab", "gull", "40:1250"), ("worldspawn", "crab", "2:17"), ("Crab", "gull", "40:1250"),
        };

        [Test]
        public void TheyAreReadInTheirOrderAndEachTimeAnew()
        {
            ISave save = Read(With(StoryBlocks.Pairs(THREE)));
            Story first = save.Story();
            Assert.That(first.Pairs.Select(Of), Is.EqualTo(THREE));
            first.Pairs.Clear();

            Assert.That(save.Story().Pairs, Has.Count.EqualTo(3));
        }

        [Test]
        public void OnlyAsManyAreReadAsAreCounted()
        {
            (uint, uint, byte[])[] blocks = StoryBlocks.Pairs(THREE);
            blocks[0].Item3[0] = 1;

            Assert.That(Read(With(blocks)).Story().Pairs.Select(Of), Is.EqualTo(THREE.Take(1)));
            Assert.That(Read(With()).Story().Pairs, Is.Empty);
            Assert.That(Read(With(StoryBlocks.Pairs())).Story().Pairs, Is.Empty);
        }

        [Test]
        public void WhatAStoryHasIsWrittenWhateverTheSaveOfItsLevelHad()
        {
            var story = new Story();
            Assert.That(Both(story, false), Is.EqualTo(StoryBlocks.Pairs().Select(one => one.Item3)));
            foreach ((string first, string second, string entry) in THREE)
            {
                story.Pairs.Add(new ClassPair(first, second, entry));
            }

            Assert.That(Both(story, false), Is.EqualTo(StoryBlocks.Pairs(THREE).Select(one => one.Item3)));
            Assert.That(Both(story, true), Is.EqualTo(StoryBlocks.Pairs(THREE).Select(one => one.Item3)));
        }

        [Test]
        public void ThereIsRoomForNineAndForThirtyNineLetters()
        {
            string longest = new string('a', 39);
            var story = new Story();
            for (int index = 0; index < 11; index++)
            {
                story.Pairs.Add(new ClassPair(index == 8 ? longest + "bc" : "x" + index, null, "1:" + index));
            }

            Assert.That(Both(story, true), Is.EqualTo(StoryBlocks.Pairs(Enumerable.Range(0, 9)
                .Select(index => (index == 8 ? longest : "x" + index, string.Empty, "1:" + index)).ToArray()).Select(one => one.Item3)));
        }

        [TestCase(3, 1200, 1)]
        [TestCase(4, 1199, 1)]
        [TestCase(4, 1204, 1)]
        [TestCase(4, 0, 1)]
        [TestCase(4, 1200, 10)]
        [TestCase(4, 1200, -1)]
        public void BrokenOnesAreNoSave(int size, int sizeOfNames, int count)
        {
            byte[] counted = BitConverter.GetBytes(count).Take(size).ToArray();
            Assert.Throws<InvalidDataException>(() => Read(With((GAME, 8, counted), (GAME, 9, new byte[sizeOfNames]))));
        }

        [Test]
        public void PairsThatAreCountedAndNotThereAreNoSave() =>
            Assert.Throws<InvalidDataException>(() => Read(With(StoryBlocks.Pairs(THREE)[0])));

        private static WrittenSave With(params (uint, uint, byte[])[] blocks)
        {
            var save = new WrittenSave(new SavedMap());
            save.Pairs.AddRange(blocks);
            return save;
        }

        private static (string, string, string) Of(ClassPair pair) => (pair.First, pair.Second, pair.Entry);

        // What is in the blocks of the two kinds, in the save of a level that began here or that had one with a pair.
        private byte[][] Both(Story story, bool isEntered)
        {
            var map = new SavedMap();
            return Written(isEntered ? Enter(map) : Read(With(StoryBlocks.Pairs(("fish", "fish", "1:1")))).Level(map), story, "Pairs")
                .Blocks.Where(one => one.Module == GAME && one.Kind is 8 or 9).Select(one => one.Bytes).ToArray();
        }
    }
}
