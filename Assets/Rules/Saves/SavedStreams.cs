using System;
using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>The block with the streams of sparks and smoke, a row for each.</summary>
    internal static class SavedStreams
    {
        private const int ROW_SIZE = 132;

        // Where a row has the number of the entity that its stream comes from.
        private const int SOURCE = 88;

        /// <summary>Leaves out the rows of all who are not in the file.</summary>
        /// <param name="content">What was in the block before.</param>
        /// <param name="inFile">The numbers of those who are.</param>
        /// <returns>The block with its head; null when nothing has to be left out.</returns>
        public static byte[] Write(Piece content, ISet<int> inFile)
        {
            var kept = new BlockBuilder();
            bool isAll = true;
            for (int at = 0; at < content.Length; at += ROW_SIZE)
            {
                Piece row = content.Part(at, Math.Min(ROW_SIZE, content.Length - at));
                if (row.Length < ROW_SIZE || inFile.Contains(row.Whole(SOURCE)))
                {
                    kept.Bytes(row.Copy());
                }
                else
                {
                    isAll = false;
                }
            }

            return isAll ? null : kept.ToBlock(BlockKinds.STREAMS);
        }
    }
}
