using System;
using System.Buffers.Binary;
using System.Globalization;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>The names of the spots on a model. A spot's number is that of a triangle.</summary>
    internal sealed class SpotTable
    {
        /// <summary>The bytes of a spot.</summary>
        public const int SPOT = NAME + sizeof(int);

        private const int NAME = 8;
        private const char NUMBER_MARK = '#';

        private readonly string[] names;
        private readonly int[] numbers;
        private readonly int triangleCount;

        private SpotTable(string[] names, int[] numbers, int triangleCount)
        {
            this.names = names;
            this.numbers = numbers;
            this.triangleCount = triangleCount;
        }

        /// <param name="start">Where the table begins.</param>
        /// <param name="triangleCount">How many triangles the model has.</param>
        public static SpotTable Read(byte[] file, int start, int count, int triangleCount)
        {
            var names = new string[count];
            var numbers = new int[count];
            for (int index = 0; index < names.Length; index++)
            {
                int at = start + index * SPOT;
                names[index] = GameText.ReadFixed(file, at, NAME);
                numbers[index] = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + NAME));
                FormatGuard.Require(numbers[index] >= 0 && numbers[index] < triangleCount,
                    $"A spot is on the triangle {numbers[index]} of {triangleCount}.");
            }

            return new SpotTable(names, numbers, triangleCount);
        }

        /// <param name="name">A name in any case, or the mark and a triangle's number.</param>
        public bool TryFind(string name, out int spot)
        {
            spot = 0;
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            if (name[0] == NUMBER_MARK && int.TryParse(
                name.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
            {
                spot = number < triangleCount ? number : 0;
                return number < triangleCount;
            }

            // The file has no room for more letters, so those behind them do not count.
            int index = Array.FindIndex(
                names, one => string.Compare(one, 0, name, 0, NAME, StringComparison.OrdinalIgnoreCase) == 0);
            spot = index < 0 ? 0 : numbers[index];
            return index >= 0;
        }
    }
}
