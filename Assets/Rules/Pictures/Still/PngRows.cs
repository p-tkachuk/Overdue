using System;
using System.IO;

namespace Overdue.Pictures
{
    /// <summary>
    /// The rows of a PNG. Each byte is stored as its difference from a guess, which is made from the bytes to its left
    /// and above it. A byte in front of each row says how the guess is made there.
    /// </summary>
    internal static class PngRows
    {
        private const int NO_GUESS = 0;
        private const int LEFT = 1;
        private const int ABOVE = 2;
        private const int MIDDLE = 3;
        private const int NEAREST = 4;

        /// <param name="filtered">The rows as they are stored, each with its byte in front.</param>
        /// <param name="rowSize">Bytes in a row, without the one in front.</param>
        /// <returns>The bytes of all pixels, the top row first.</returns>
        /// <exception cref="InvalidDataException">A row has an unknown way to guess.</exception>
        public static byte[] Restore(byte[] filtered, int rowSize, int pixelSize)
        {
            int count = filtered.Length / (rowSize + 1);
            var samples = new byte[count * rowSize];

            // Above the first row all bytes count as 0.
            ReadOnlySpan<byte> above = new byte[rowSize];
            for (int number = 0; number < count; number++)
            {
                int source = number * (rowSize + 1);
                Span<byte> row = samples.AsSpan(number * rowSize, rowSize);
                filtered.AsSpan(source + 1, rowSize).CopyTo(row);
                RestoreRow(filtered[source], row, above, pixelSize);
                above = row;
            }

            return samples;
        }

        private static void RestoreRow(int guess, Span<byte> row, ReadOnlySpan<byte> above, int pixelSize)
        {
            switch (guess)
            {
                case NO_GUESS:
                    break;
                case LEFT:
                    for (int at = pixelSize; at < row.Length; at++)
                    {
                        row[at] += row[at - pixelSize];
                    }

                    break;
                case ABOVE:
                    for (int at = 0; at < row.Length; at++)
                    {
                        row[at] += above[at];
                    }

                    break;
                case MIDDLE:
                    for (int at = 0; at < row.Length; at++)
                    {
                        int left = at < pixelSize ? 0 : row[at - pixelSize];
                        row[at] += (byte)((left + above[at]) / 2);
                    }

                    break;
                case NEAREST:
                    for (int at = 0; at < row.Length; at++)
                    {
                        row[at] += at < pixelSize
                            ? above[at]
                            : Nearest(row[at - pixelSize], above[at], above[at - pixelSize]);
                    }

                    break;
                default:
                    throw new InvalidDataException($"A row of a PNG has the unknown filter {guess}.");
            }
        }

        // The one of the three that is nearest to left + above - corner; the first of them when two are as near.
        private static byte Nearest(int left, int above, int corner)
        {
            int fromLeft = Math.Abs(above - corner);
            int fromAbove = Math.Abs(left - corner);
            int fromCorner = Math.Abs(left + above - 2 * corner);
            if (fromLeft <= fromAbove && fromLeft <= fromCorner)
            {
                return (byte)left;
            }

            return (byte)(fromAbove <= fromCorner ? above : corner);
        }
    }
}
