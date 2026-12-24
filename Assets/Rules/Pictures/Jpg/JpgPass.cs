using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>
    /// Which waves a scan brings, and which bits of them. A baseline picture has all in one pass; a progressive one
    /// gets sharper from pass to pass.
    /// </summary>
    internal sealed class JpgPass
    {
        private const int BIT_SHIFT = 4;
        private const int BIT_MASK = 0x0F;
        private const int HIGHEST_BIT = 13;

        private JpgPass(bool isProgressive, int first, int last, int knownBit, int lowestBit)
        {
            IsProgressive = isProgressive;
            First = first;
            Last = last;
            KnownBit = knownBit;
            LowestBit = lowestBit;
        }

        /// <summary>All of all waves.</summary>
        public static JpgPass Whole { get; } = new JpgPass(false, 0, JpgBlock.SIZE - 1, 0, 0);

        public bool IsProgressive { get; }

        /// <summary>The first of its waves. 0 is the mean of the block.</summary>
        public int First { get; }

        public int Last { get; }

        /// <summary>The lowest bit that is known from the pass before.</summary>
        public int KnownBit { get; }

        /// <summary>The lowest bit that this pass brings.</summary>
        public int LowestBit { get; }

        /// <summary>Whether it brings one more bit of waves that are known already.</summary>
        public bool IsRefining => KnownBit > 0;

        /// <summary>Whether it brings the means of the blocks, and in a progressive picture nothing else.</summary>
        public bool HasMeans => First == 0;

        /// <param name="bits">The known bit in the upper half, the lowest in the lower.</param>
        /// <exception cref="InvalidDataException">There is no such pass.</exception>
        public static JpgPass Progressive(int first, int last, int bits)
        {
            int knownBit = bits >> BIT_SHIFT;
            int lowestBit = bits & BIT_MASK;
            FormatGuard.Require(
                (first == 0 ? last == 0 : first <= last && last < JpgBlock.SIZE)
                    && knownBit <= HIGHEST_BIT && lowestBit <= HIGHEST_BIT,
                "A JPG has a scan of waves that there are not.");
            return new JpgPass(true, first, last, knownBit, lowestBit);
        }
    }
}
