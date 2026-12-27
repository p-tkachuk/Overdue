using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Settings;

namespace Overdue.Saves
{
    /// <summary>The block that says what the keys do.</summary>
    internal static class SavedKeys
    {
        private const int SETS = 4;
        private const int KEYS = 256;

        /// <param name="content">Null when there is no block.</param>
        /// <returns>
        /// The lines of all keys for each set from the first to the one in use, empty for none; no set when there is no
        /// block.
        /// </returns>
        /// <exception cref="InvalidDataException">It ends too soon, or a set is in use that no save has.</exception>
        public static IReadOnlyList<IReadOnlyList<string>> Read(Piece? content)
        {
            if (!(content is Piece there))
            {
                return Array.Empty<IReadOnlyList<string>>();
            }

            var reader = new PieceReader(there);
            var sets = new string[SETS][];
            for (int set = 0; set < SETS; set++)
            {
                sets[set] = ReadSet(reader);
            }

            int inUse = reader.Whole();
            FormatGuard.Require(inUse >= 0 && inUse < SETS, "In the save a set of keys is in use that is not there.");
            return sets.Take(inUse + 1).ToArray();
        }

        /// <summary>The block with its head.</summary>
        public static byte[] Write(IKeys keys)
        {
            var block = new BlockBuilder();
            for (int set = 0; set < SETS; set++)
            {
                for (int key = 0; key < KEYS; key++)
                {
                    string line = keys.Line(set, key);
                    if (string.IsNullOrEmpty(line))
                    {
                        block.Byte(0);
                    }
                    else
                    {
                        block.Byte(1).Text(line);
                    }
                }
            }

            return block.Whole(keys.InUse).ToBlock(BlockKinds.KEYS);
        }

        private static string[] ReadSet(PieceReader reader)
        {
            var lines = new string[KEYS];
            for (int key = 0; key < KEYS; key++)
            {
                lines[key] = reader.Byte() == 0 ? string.Empty : reader.Text();
            }

            return lines;
        }
    }
}
