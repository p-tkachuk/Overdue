using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The pairs of classes for whose meeting a dialog has named an entry: a row for the first ones, one for the second
    /// ones, and one for the entries. The block is there only when there are any.
    /// </summary>
    internal sealed class PairNamesPart : SinglePart
    {
        private const int FIELD_SIZE = 40;
        private const int ROW_SIZE = 10 * FIELD_SIZE;

        // Where the rows begin.
        private const int FIRST = 0;
        private const int SECOND = ROW_SIZE;
        private const int ENTRY = 2 * ROW_SIZE;
        private const int SIZE = 3 * ROW_SIZE;

        public PairNamesPart()
            : base(BlockKinds.NAMES_OF_PAIRS)
        {
        }

        public override IEnumerable<byte[]> Write(Story story, Level level)
        {
            int count = PairCountPart.CountOf(story);
            if (count == 0)
            {
                return Array.Empty<byte[]>();
            }

            var content = new byte[SIZE];
            var rows = new Draft(content, 0);
            for (int index = 0; index < count; index++)
            {
                ClassPair pair = story.Pairs[index];
                int at = index * FIELD_SIZE;
                rows.Field(FIRST + at, FIELD_SIZE, pair.First);
                rows.Field(SECOND + at, FIELD_SIZE, pair.Second);
                rows.Field(ENTRY + at, FIELD_SIZE, pair.Entry);
            }

            return new[] { content };
        }

        /// <param name="story">Has as many pairs as the save counts, still without their names.</param>
        protected override void Read(PieceReader reader, Story story)
        {
            Piece rows = reader.Take(SIZE);
            FormatGuard.Require(reader.IsAtEnd, "In the save there is too much about the pairs of classes.");
            for (int index = 0; index < story.Pairs.Count; index++)
            {
                int at = index * FIELD_SIZE;
                story.Pairs[index] = new ClassPair(
                    rows.Field(FIRST + at, FIELD_SIZE), rows.Field(SECOND + at, FIELD_SIZE),
                    rows.Field(ENTRY + at, FIELD_SIZE));
            }
        }
    }
}
