using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// How many pairs of classes there are for whose meeting a dialog has named an entry. Their names are in a block of
    /// their own, see <see cref="PairNamesPart"/>.
    /// </summary>
    internal sealed class PairCountPart : SinglePart
    {
        /// <summary>There is room for so many.</summary>
        public const int MOST = 9;

        public PairCountPart()
            : base(BlockKinds.PAIRS)
        {
        }

        /// <summary>Whether a save has any pairs, so that it has to have their names too.</summary>
        /// <param name="blocks">Those of the save, of any kind. The one with the count is as it should be.</param>
        public static bool IsAnyIn(IEnumerable<Block> blocks) =>
            blocks.Where(block => block.Is(BlockKinds.PAIRS)).Take(1).Any(block => block.Content.Whole(0) != 0);

        public override IEnumerable<byte[]> Write(Story story, Level level) =>
            new[] { new BlockBuilder().Whole(CountOf(story)).ToArray() };

        /// <summary>How many of its pairs a story has in a save.</summary>
        public static int CountOf(Story story) => Math.Min(story.Pairs.Count, MOST);

        /// <exception cref="InvalidDataException">The block is not as it should be.</exception>
        protected override void Read(PieceReader reader, Story story)
        {
            int count = reader.Count();
            FormatGuard.Require(
                reader.IsAtEnd && count <= MOST, "In the save the pairs of classes are not counted as they should be.");
            for (int left = count; left > 0; left--)
            {
                // The names come from the other block.
                story.Pairs.Add(new ClassPair(string.Empty, string.Empty, string.Empty));
            }
        }
    }
}
