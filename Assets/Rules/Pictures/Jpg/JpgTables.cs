using System;
using System.Buffers.Binary;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>The tables that a JPG has at the moment. It may bring new ones between its scans.</summary>
    internal sealed class JpgTables
    {
        private const int COUNT = 4;

        // A table begins with a byte that has its kind in the upper half and its number in the lower one.
        private const int KIND_SHIFT = 4;
        private const int NUMBER_MASK = 0x0F;

        private readonly ushort[][] steps = new ushort[COUNT][];
        private readonly JpgCodes[] meanCodes = new JpgCodes[COUNT];
        private readonly JpgCodes[] waveCodes = new JpgCodes[COUNT];

        /// <summary>After how many units a restart mark comes; 0 for never.</summary>
        public int RestartInterval { get; private set; }

        /// <summary>By how much each wave of a block has been divided, by its place; null when there is none.</summary>
        public ushort[] Steps(int number) => Get(steps, number);

        /// <summary>The codes for the mean of a block; null when there are none.</summary>
        public JpgCodes MeanCodes(int number) => Get(meanCodes, number);

        /// <summary>The codes for the waves of a block; null when there are none.</summary>
        public JpgCodes WaveCodes(int number) => Get(waveCodes, number);

        public void ReadRestartInterval(ReadOnlySpan<byte> content)
        {
            FormatGuard.Require(content.Length >= sizeof(ushort), "A JPG's restart interval is cut off.");
            RestartInterval = BinaryPrimitives.ReadUInt16BigEndian(content);
        }

        /// <exception cref="InvalidDataException">It is broken.</exception>
        public void ReadSteps(ReadOnlySpan<byte> content)
        {
            while (!content.IsEmpty)
            {
                int stepSize = content[0] >> KIND_SHIFT == 0 ? sizeof(byte) : sizeof(ushort);
                int number = content[0] & NUMBER_MASK;
                content = content.Slice(1);
                FormatGuard.Require(
                    number < COUNT && content.Length >= JpgBlock.SIZE * stepSize, "A JPG's table of steps is broken.");
                var table = new ushort[JpgBlock.SIZE];
                for (int wave = 0; wave < JpgBlock.SIZE; wave++)
                {
                    table[JpgBlock.Place(wave)] = stepSize == sizeof(byte)
                        ? content[wave]
                        : BinaryPrimitives.ReadUInt16BigEndian(content.Slice(wave * stepSize));
                }

                steps[number] = table;
                content = content.Slice(JpgBlock.SIZE * stepSize);
            }
        }

        /// <exception cref="InvalidDataException">They are broken.</exception>
        public void ReadCodes(ReadOnlySpan<byte> content)
        {
            while (!content.IsEmpty)
            {
                JpgCodes[] kind = content[0] >> KIND_SHIFT == 0 ? meanCodes : waveCodes;
                int number = content[0] & NUMBER_MASK;
                content = content.Slice(1);
                FormatGuard.Require(
                    number < COUNT && content.Length >= JpgCodes.LONGEST, "A JPG's table of codes is broken.");
                ReadOnlySpan<byte> counts = content.Slice(0, JpgCodes.LONGEST);
                int total = 0;
                foreach (byte count in counts)
                {
                    total += count;
                }

                content = content.Slice(JpgCodes.LONGEST);
                FormatGuard.Require(content.Length >= total, "A JPG's table of codes is cut off.");
                kind[number] = new JpgCodes(counts, content.Slice(0, total));
                content = content.Slice(total);
            }
        }

        private static T Get<T>(T[] tables, int number)
            where T : class => number < COUNT ? tables[number] : null;
    }
}
