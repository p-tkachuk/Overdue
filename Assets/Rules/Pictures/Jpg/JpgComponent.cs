using System;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>One of the three colours of a JPG: the waves of its blocks, as far as they have been read.</summary>
    internal sealed class JpgComponent
    {
        private const int NOTHING = -1;

        // For each wave the lowest bit that has been read of it.
        private readonly int[] lowestBits = new int[JpgBlock.SIZE];

        /// <param name="blocksWide">Its blocks beside each other, with those beyond the picture's edge.</param>
        public JpgComponent(int name, int stepsNumber, int blocksWide, int blocksHigh)
        {
            Name = name;
            StepsNumber = stepsNumber;
            BlocksWide = blocksWide;
            Waves = new short[blocksWide * blocksHigh * JpgBlock.SIZE];
            Array.Fill(lowestBits, NOTHING);
        }

        /// <summary>The number by which the file calls it.</summary>
        public int Name { get; }

        /// <summary>The number of the table with its steps.</summary>
        public int StepsNumber { get; }

        /// <summary>
        /// By how much its waves have been divided. They are those that the file had when its first scan began.
        /// </summary>
        public ushort[] Steps { get; set; }

        public int BlocksWide { get; }

        /// <summary>The waves of each block by their places, the blocks row by row.</summary>
        public short[] Waves { get; }

        /// <summary>Whether at least the mean of each block is there.</summary>
        public bool HasMeans => lowestBits[0] != NOTHING;

        /// <summary>Whether every bit of every wave is there.</summary>
        public bool IsWhole => Array.TrueForAll(lowestBits, bit => bit == 0);

        /// <summary>
        /// Notes that a pass is read. Each has to bring something new, so a file cannot keep its reader busy for long.
        /// </summary>
        /// <exception cref="InvalidDataException">It does not follow what has been read before.</exception>
        public void Note(JpgPass pass)
        {
            for (int wave = pass.First; wave <= pass.Last; wave++)
            {
                FormatGuard.Require(
                    pass.IsRefining
                        ? lowestBits[wave] == pass.KnownBit && pass.LowestBit == pass.KnownBit - 1
                        : lowestBits[wave] == NOTHING,
                    "A JPG brings its waves in a wrong order.");
                lowestBits[wave] = pass.LowestBit;
            }
        }
    }
}
