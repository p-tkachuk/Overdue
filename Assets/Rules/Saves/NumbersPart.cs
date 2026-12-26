using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The numbers of the dialogs: one block with a row for each, its name and its value. The rows stand in an order
    /// that comes from the names.
    /// </summary>
    internal sealed class NumbersPart : IStoryPart
    {
        private const int ROW_SIZE = SavedName.SIZE + Piece.NUMBER_SIZE;

        // From these comes the place of a name among the rows.
        private const int FACTOR = 31;
        private const int PLACES = 131072;

        public (uint Module, uint Kind) Kind => BlockKinds.NUMBERS;

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            foreach (Piece content in contents)
            {
                FormatGuard.Require(content.Length % ROW_SIZE == 0, "A number of the save's dialogs is cut off.");
            }

            return story => Read(contents[0], story);
        }

        public IEnumerable<byte[]> Write(Story story, Level level)
        {
            // Of several in one place the one that was made last comes first.
            IEnumerable<(string Name, double Number)> rows = story.Variables.Numbers
                .Select(one => (Name: SavedName.AsRead(one.Key), one.Value))
                .Reverse().OrderBy(row => PlaceOf(row.Name));
            var block = new BlockBuilder();
            foreach ((string name, double number) in rows)
            {
                block.Bytes(SavedName.Write(name)).Number((float)number);
            }

            return new[] { block.ToArray() };
        }

        // From the last row to the first: then they come in the order in which they were made, where that counts.
        private static void Read(Piece rows, Story story)
        {
            for (int at = rows.Length - ROW_SIZE; at >= 0; at -= ROW_SIZE)
            {
                story.Variables.Set(rows.Field(at, SavedName.SIZE), rows.Number(at + SavedName.SIZE));
            }
        }

        // Large and small letters give the same.
        private static int PlaceOf(string name)
        {
            int place = 0;
            foreach (char letter in name)
            {
                int code = letter >= 'a' && letter <= 'z' ? letter - 'a' + 'A' : letter;
                place = (place * FACTOR + code) % PLACES;
            }

            return place;
        }
    }
}
