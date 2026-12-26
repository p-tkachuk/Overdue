using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the tests of a story in a save have in common: blocks are read into one, and one is written.</summary>
    internal abstract class StoryTestBase : SaveTestBase
    {
        protected const uint GAME = 1, DIALOGS = 1253, PARTY = 1242942782;

        protected static readonly SavedMap MAP = new SavedMap();

        /// <summary>A save with these blocks beside those of its level.</summary>
        protected static WrittenSave SaveOf(params (uint, uint, byte[])[] blocks)
        {
            var save = new WrittenSave(MAP);
            save.Behind.AddRange(blocks);
            return save;
        }

        protected Story Read(params (uint, uint, byte[])[] blocks) => Read(SaveOf(blocks)).Story();

        /// <summary>The save of a story, in a level that says nothing of it.</summary>
        protected UnpackedSave Write(Story story) => Write(story, new WrittenSave(MAP));

        /// <summary>The same with the level of a save that had a story of its own.</summary>
        protected UnpackedSave Write(Story story, WrittenSave ofLevel)
        {
            ISaves saves = SavesUnderTest.Create(Parts);
            return new UnpackedSave(saves.Write(story, saves.Read(ofLevel.File()).Level(MAP), "At sea"));
        }

        /// <summary>The save of a story that began here, after something was done to it.</summary>
        protected UnpackedSave Write(Action<Story> change)
        {
            var story = new Story();
            change(story);
            return Write(story);
        }

        /// <summary>The blocks of a story are read, and it is written again.</summary>
        protected UnpackedSave WriteAgain(params (uint, uint, byte[])[] blocks) => Write(Read(blocks));

        /// <summary>What is in the blocks of a kind, in the order of the file.</summary>
        protected static IEnumerable<byte[]> Of(UnpackedSave save, uint module, uint kind) =>
            save.Blocks.Where(one => one.Module == module && one.Kind == kind).Select(one => one.Bytes);

        /// <summary>The same for blocks that a test has made.</summary>
        protected static IEnumerable<byte[]> BytesOf(params (uint Module, uint Kind, byte[] Bytes)[] blocks) =>
            blocks.Select(one => one.Bytes);
    }
}
