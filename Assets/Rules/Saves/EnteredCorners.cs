using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the table of the corners of paths for a level that comes from no save. By it the first program knows which
    /// way somebody can walk.
    /// </summary>
    internal sealed class EnteredCorners
    {
        // Stands in every table behind the count: to so many corners one can lead.
        private const int MOST_WAYS = 8;

        private const int IN_USE = 1;
        private const int NO_CORNER = -1;

        private const char BETWEEN_NAMES = ';';

        // A corner with this target takes away who comes there, and one with this wait keeps him for good.
        private const string TAKES_AWAY = "!kill";
        private const double FOR_GOOD = -1;

        private readonly Entity[] corners;

        // The rows of the corners with a name, and all names that somebody has or had.
        private readonly ILookup<string, int> rowsByName;
        private readonly HashSet<string> names;

        public EnteredCorners(Level level)
        {
            corners = level.Entities.Where(entity => Classes.Of(entity) == Classes.CORNER).ToArray();
            rowsByName = Enumerable.Range(0, corners.Length)
                .ToLookup(row => corners[row].Words.Find(WordKeys.NAME), StringComparer.OrdinalIgnoreCase);

            // Who was taken from the level counts too, or a corner would be of no use any more where he stood.
            names = new HashSet<string>(
                level.Entities.Select(entity => entity.Words).Concat(level.Map.Things)
                    .Select(words => words.Find(WordKeys.NAME)).Where(name => name.Length > 0),
                StringComparer.OrdinalIgnoreCase);
        }

        /// <returns>The block with its head.</returns>
        public byte[] Make()
        {
            BlockBuilder block = new BlockBuilder().Whole(corners.Length).Whole(MOST_WAYS);
            for (int row = 0; row < corners.Length; row++)
            {
                Write(row, block);
            }

            return block.ToBlock(BlockKinds.CORNERS);
        }

        private static bool IsEnd(Entity corner, string target) =>
            target.Length == 0 || Classes.Is(target, TAKES_AWAY) || corner.Words.Number(WordKeys.WAIT) == FOR_GOOD;

        private void Write(int row, BlockBuilder block)
        {
            Entity corner = corners[row];
            string target = corner.Words.Find(WordKeys.TARGET);
            bool isEnd = IsEnd(corner, target);
            int[] ways = isEnd ? Array.Empty<int>() : WaysFrom(row, target);
            bool isOfUse = corner.Words.Find(WordKeys.NAME).Length > 0
                && (isEnd || ways.Length > 0 || names.Contains(target));
            if (!isOfUse)
            {
                block.Bytes(new byte[SavedCorners.ROW_SIZE]);
                return;
            }

            block.Whole(IN_USE).Whole(corner.Number);
            for (int way = 0; way < MOST_WAYS; way++)
            {
                block.Whole(way < ways.Length ? ways[way] : NO_CORNER);
            }

            block.Whole(ways.Length);
        }

        private int[] WaysFrom(int row, string target) => target.Split(BETWEEN_NAMES)
            .Where(name => name.Length > 0).SelectMany(name => rowsByName[name]).Where(other => other != row).Distinct()
            .Take(MOST_WAYS).ToArray();
    }
}
