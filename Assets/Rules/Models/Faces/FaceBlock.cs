using System;
using System.Collections.Generic;
using System.Globalization;

namespace Overdue.Models
{
    /// <summary>Bytes that stand at the end of a text about a model, written as letters.</summary>
    internal sealed class FaceBlock
    {
        private const char HEAD = '$';
        private const char BYTES = '&';
        private const char BETWEEN = ':';

        // Of the head: the name, how many bytes there are, and how many are written.
        private const int PARTS = 3;

        // What a letter stands for, and what it takes to make a byte.
        private const int LETTER_BITS = 6;
        private const int BYTE_BITS = 8;

        private static readonly char[] LINE_ENDS = { '\r', '\n' };
        private static readonly char[] BLANKS = { ' ', '\t' };

        private readonly int length;
        private readonly int written;
        private readonly List<byte> bytes = new List<byte>();

        // What the last letters have left for the next byte.
        private int rest;
        private int restBits;
        private bool isDamaged;

        private FaceBlock(string name, int length, int written)
        {
            Name = name;
            this.length = length;
            this.written = written;
        }

        public string Name { get; }

        /// <summary>The blocks of a text that are whole, in their order.</summary>
        public static IReadOnlyList<FaceBlock> ReadAll(string text)
        {
            var blocks = new List<FaceBlock>();
            FaceBlock block = null;
            for (int start = 0; start < text.Length;)
            {
                int end = text.IndexOfAny(LINE_ENDS, start);
                end = end < 0 ? text.Length : end;
                ReadOnlySpan<char> line = text.AsSpan(start, end - start).Trim(BLANKS);
                start = end + 1;
                if (line.Length > 0 && line[0] == HEAD)
                {
                    block = Begin(line.Slice(1).ToString());
                    if (block != null)
                    {
                        blocks.Add(block);
                    }
                }
                else if (line.Length > 0 && line[0] == BYTES)
                {
                    block?.Add(line.Slice(1));
                }
            }

            blocks.RemoveAll(one => !one.IsWhole);
            return blocks;
        }

        private bool IsWhole => !isDamaged && bytes.Count == written;

        public byte[] ToArray() => bytes.GetRange(0, length).ToArray();

        // Null for a head that cannot be read: what follows it is no block.
        private static FaceBlock Begin(string head)
        {
            string[] parts = head.Split(BETWEEN);
            return parts.Length >= PARTS && TryReadCount(parts[1], out int length)
                && TryReadCount(parts[2], out int written) && length <= written
                ? new FaceBlock(parts[0], length, written)
                : null;
        }

        private static bool TryReadCount(string part, out int count) =>
            int.TryParse(part, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out count) && count >= 0;

        private void Add(ReadOnlySpan<char> letters)
        {
            foreach (char letter in letters)
            {
                if (bytes.Count == written)
                {
                    return;
                }

                int bits = BitsOf(letter);
                isDamaged |= bits < 0;
                rest = ((rest << LETTER_BITS) | (bits & ((1 << LETTER_BITS) - 1))) & ushort.MaxValue;
                restBits += LETTER_BITS;
                if (restBits >= BYTE_BITS)
                {
                    restBits -= BYTE_BITS;
                    bytes.Add((byte)(rest >> restBits));
                }
            }
        }

        // Below 0 for a letter that stands for nothing.
        private static int BitsOf(char letter)
        {
            const int DIGITS = 10;
            const int LETTERS = 26;
            const int POINT = DIGITS + LETTERS + LETTERS;
            const int SLASH = POINT + 1;
            return letter switch
            {
                >= '0' and <= '9' => letter - '0',
                >= 'A' and <= 'Z' => letter - 'A' + DIGITS,
                >= 'a' and <= 'z' => letter - 'a' + DIGITS + LETTERS,
                '.' => POINT,
                '/' => SLASH,
                _ => -1,
            };
        }
    }
}
