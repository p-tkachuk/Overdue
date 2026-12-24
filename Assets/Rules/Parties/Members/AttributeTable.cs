using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// The attributes of characters and monsters at each level, by a table of the installed copy that has them for two
    /// levels.
    /// </summary>
    internal sealed class AttributeTable
    {
        private const string TABLE = "AttributeLevels";
        private const int NUMBER_SIZE = sizeof(int);

        // Of each attribute the number at the first level, and that at the later one.
        private const int NUMBERS = 2;
        private const int ATTRIBUTES = 3;
        private const int ROW = ATTRIBUTES * NUMBERS;

        private const int LEVELS_BETWEEN = 39;

        // The rows of the table. All who are not among them have the one behind.
        private static readonly IReadOnlyList<string> NAMES =
            new[] { "Boots", "Grumpos", "PAL", "Rho", "Democratus", "Stiletto", "Paco" };

        // Empty when the copy does not have it.
        private readonly Lazy<int[]> numbers;

        public AttributeTable(IGameTexts texts)
        {
            numbers = new Lazy<int[]>(() => Read(texts.Table(TABLE)));
        }

        public Attributes At(string name, int level)
        {
            if (name == null || numbers.Value.Length == 0)
            {
                return default;
            }

            int row = 0;
            while (row < NAMES.Count && !string.Equals(NAMES[row], name, StringComparison.OrdinalIgnoreCase))
            {
                row++;
            }

            return new Attributes(At(row, 0, level), At(row, 1, level), At(row, 2, level));
        }

        // On a straight line through both levels, and on beyond them.
        private int At(int row, int attribute, int level)
        {
            int at = row * ROW + attribute * NUMBERS;
            long first = numbers.Value[at];
            long later = numbers.Value[at + 1];
            return (int)((first * LEVELS_BETWEEN + (later - first) * (level - Levels.FIRST)) / LEVELS_BETWEEN);
        }

        private static int[] Read(byte[] table)
        {
            int count = (NAMES.Count + 1) * ROW;
            if (table == null || table.Length != count * NUMBER_SIZE)
            {
                return Array.Empty<int>();
            }

            var read = new int[count];
            for (int number = 0; number < count; number++)
            {
                read[number] = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(number * NUMBER_SIZE));
            }

            return read;
        }
    }
}
