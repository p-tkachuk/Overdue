using System;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>One of a JPG's tables of codes: frequent values have short ones.</summary>
    internal sealed class JpgCodes
    {
        public const int LONGEST = 16;

        // Codes up to this length are looked up at once.
        private const int SHORT = 9;
        private const int BITS_A_BYTE = 8;

        // For each row of SHORT bits: the length of the code that it begins with, and behind it the value. 0 for none.
        private readonly ushort[] shortCodes = new ushort[1 << SHORT];

        // For each length: the first number that is no code of it any more, and where its values begin, less its first
        // code.
        private readonly int[] ends = new int[LONGEST + 1];
        private readonly int[] offsets = new int[LONGEST + 1];
        private readonly byte[] values;

        /// <param name="counts">How many codes there are of each length, from 1 on.</param>
        /// <param name="values">The values, those with the shortest codes first.</param>
        /// <exception cref="InvalidDataException">There are more codes than fit.</exception>
        public JpgCodes(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> values)
        {
            this.values = values.ToArray();
            int code = 0;
            int number = 0;
            for (int length = 1; length <= LONGEST; length++)
            {
                offsets[length] = number - code;
                for (int left = counts[length - 1]; left > 0; left--)
                {
                    FormatGuard.Require(code < 1 << length, "A JPG has more codes than fit.");
                    if (length <= SHORT)
                    {
                        int first = code << (SHORT - length);
                        shortCodes.AsSpan(first, 1 << (SHORT - length))
                            .Fill((ushort)(length << BITS_A_BYTE | this.values[number]));
                    }

                    code++;
                    number++;
                }

                ends[length] = code;
                code *= 2;
            }
        }

        /// <summary>Takes a code, and gives its value.</summary>
        /// <exception cref="InvalidDataException">What comes is no code.</exception>
        public int Read(JpgBits bits)
        {
            int ahead = bits.Peek();
            int shortCode = shortCodes[ahead >> (JpgBits.PEEKED - SHORT)];
            if (shortCode != 0)
            {
                bits.Take(shortCode >> BITS_A_BYTE);
                return shortCode & byte.MaxValue;
            }

            for (int length = SHORT + 1; length <= LONGEST; length++)
            {
                int code = ahead >> (JpgBits.PEEKED - length);
                if (code < ends[length])
                {
                    bits.Take(length);
                    return values[code + offsets[length]];
                }
            }

            throw new InvalidDataException("A JPG has an unknown code.");
        }
    }
}
