using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>All kinds of a story's blocks that have a record.</summary>
    internal sealed class StoryParts
    {
        private readonly IStoryPart[] parts;

        /// <param name="bugs">Reads and writes the box of bugs.</param>
        public StoryParts(IBugs bugs)
        {
            // A kind of blocks that gets a record of its own is to be added here, and nowhere else.
            parts = new IStoryPart[]
            {
                new GonePart(),
                new PairCountPart(),
                new PairNamesPart(),
                new BugsPart(bugs),
                new PartyPart(),
                new ShopsPart(),
                new WaitingPart(),
                new WorthPart(),
                new NumbersPart(),
                new TextsPart(),
                new ArraysPart(BlockKinds.LONG_ARRAYS, 'A', 'D', Variables.LONG_ARRAY),
                new ArraysPart(BlockKinds.SHORT_ARRAYS, 'E', 'Z', Variables.SHORT_ARRAY),
                new WindowsPart(),
                new OpenedPart(),
                new LevelEnteredPart(),
                new FilesPart(),
            };
        }

        public IReadOnlyList<IStoryPart> All => parts;

        /// <summary>Whether a block is one of those that have a record in a story.</summary>
        public bool Has(in Block block)
        {
            foreach (IStoryPart part in parts)
            {
                if (block.Is(part.Kind))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>All these blocks as a story has them now, each with its head.</summary>
        /// <param name="level">The one that is saved with it.</param>
        public IEnumerable<byte[]> Write(Story story, Level level) => parts.SelectMany(
            part => part.Write(story, level).Select(content => new BlockBuilder().Bytes(content).ToBlock(part.Kind)));
    }
}
