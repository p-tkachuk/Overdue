using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The blocks of a story that have a record, read and checked. It never changes.</summary>
    internal sealed class SavedStory
    {
        // A kind of blocks that gets a record of its own is to be added here, and nowhere else.
        private static readonly IStoryPart[] PARTS =
        {
            new GonePart(),
            new NumbersPart(),
            new TextsPart(),
            new ArraysPart(BlockKinds.LONG_ARRAYS, 'A', 'D', Variables.LONG_ARRAY),
            new ArraysPart(BlockKinds.SHORT_ARRAYS, 'E', 'Z', Variables.SHORT_ARRAY),
            new WindowsPart(),
            new OpenedPart(),
            new LevelEnteredPart(),
            new FilesPart(),
        };

        private readonly List<Action<Story>> found = new List<Action<Story>>();

        /// <param name="blocks">Those of a save. Others that are among them do not count here.</param>
        /// <exception cref="InvalidDataException">One of them is not as it should be.</exception>
        public SavedStory(IReadOnlyList<Block> blocks)
        {
            foreach (IStoryPart part in PARTS)
            {
                Piece[] contents = blocks.Where(block => block.Is(part.Kind)).Select(block => block.Content).ToArray();
                if (contents.Length > 0)
                {
                    found.Add(part.Read(contents));
                }
            }
        }

        /// <summary>Whether a block is one of those that have a record in a story.</summary>
        public static bool Has(in Block block)
        {
            foreach (IStoryPart part in PARTS)
            {
                if (block.Is(part.Kind))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>All these blocks as a story has them now, each with its head.</summary>
        public static IEnumerable<byte[]> Write(Story story) => PARTS.SelectMany(
            part => part.Write(story).Select(content => new BlockBuilder().Bytes(content).ToBlock(part.Kind)));

        /// <summary>Puts all that the blocks say into the records of a new story.</summary>
        public void PutInto(Story story)
        {
            foreach (Action<Story> put in found)
            {
                put(story);
            }
        }
    }
}
