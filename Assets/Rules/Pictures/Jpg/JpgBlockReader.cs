using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Reads what one scan has for the blocks of one colour, block by block.</summary>
    internal sealed class JpgBlockReader
    {
        // A mean is told as the difference from the one before, which has no more bits than this.
        private const int LONGEST_MEAN = 11;

        // A code for waves says in its upper half how many of them are 0 before the next one, and in its lower half how
        // many bits that one has.
        private const int ZEROS_SHIFT = 4;
        private const int LENGTH_MASK = 0x0F;

        // With a length of 0 it is no wave: this many zeros and one more, or else the end of the block.
        private const int MOST_ZEROS = 15;

        private readonly JpgBits bits;
        private readonly JpgPass pass;
        private readonly JpgCodes meanCodes;
        private readonly JpgCodes waveCodes;
        private readonly short[] waves;

        private int mean;

        // How many of the next blocks have nothing more in this pass.
        private int emptyBlocks;

        /// <exception cref="InvalidDataException">The file does not have the codes for it.</exception>
        public JpgBlockReader(
            JpgBits bits, JpgPass pass, JpgComponent component, JpgCodes meanCodes, JpgCodes waveCodes)
        {
            this.bits = bits;
            this.pass = pass;
            this.meanCodes = meanCodes;
            this.waveCodes = waveCodes;
            waves = component.Waves;
            bool needsMeans = pass.HasMeans && !pass.IsRefining;
            bool needsWaves = !pass.IsProgressive || !pass.HasMeans;
            FormatGuard.Require(
                (meanCodes != null || !needsMeans) && (waveCodes != null || !needsWaves),
                "A JPG has no codes for a scan.");
        }

        /// <summary>Forgets what was before, as after a restart mark.</summary>
        public void Reset()
        {
            mean = 0;
            emptyBlocks = 0;
        }

        /// <param name="block">Where the block begins among the colour's waves.</param>
        public void Read(int block)
        {
            if (!pass.IsProgressive)
            {
                ReadMean(block);
                ReadWaves(block, 1);
            }
            else if (pass.HasMeans && !pass.IsRefining)
            {
                ReadMean(block);
            }
            else if (pass.HasMeans)
            {
                waves[block] |= (short)(bits.Read(1) << pass.LowestBit);
            }
            else if (!pass.IsRefining)
            {
                ReadWaves(block, pass.First);
            }
            else
            {
                RefineWaves(block);
            }
        }

        private void ReadMean(int block)
        {
            int length = meanCodes.Read(bits);
            FormatGuard.Require(length <= LONGEST_MEAN, "A JPG has a mean that is too large.");
            mean += bits.ReadSigned(length);
            waves[block] = (short)(mean << pass.LowestBit);
        }

        private void ReadWaves(int block, int first)
        {
            if (emptyBlocks > 0)
            {
                emptyBlocks--;
                return;
            }

            for (int wave = first; wave <= pass.Last; wave++)
            {
                int code = waveCodes.Read(bits);
                int zeros = code >> ZEROS_SHIFT;
                int length = code & LENGTH_MASK;
                if (length == 0 && zeros < MOST_ZEROS)
                {
                    emptyBlocks = ReadEmptyBlocks(zeros) - 1;
                    return;
                }

                wave += zeros;
                if (length > 0)
                {
                    FormatGuard.Require(wave <= pass.Last, "A JPG has more waves than a block.");
                    waves[block + JpgBlock.Place(wave)] = (short)(bits.ReadSigned(length) << pass.LowestBit);
                }
            }
        }

        // This block and those after it. A baseline picture only ever has the code for this one.
        private int ReadEmptyBlocks(int length)
        {
            FormatGuard.Require(pass.IsProgressive || length == 0, "A JPG has an unknown code.");
            return (1 << length) + bits.Read(length);
        }

        // Each wave that is not 0 yet gets a further bit; the codes tell which ones begin now.
        private void RefineWaves(int block)
        {
            int wave = pass.First;
            while (emptyBlocks == 0 && wave <= pass.Last)
            {
                int code = waveCodes.Read(bits);
                int zeros = code >> ZEROS_SHIFT;
                int length = code & LENGTH_MASK;
                FormatGuard.Require(length <= 1, "A JPG refines a wave by more than a bit.");
                if (length == 0 && zeros < MOST_ZEROS)
                {
                    emptyBlocks = ReadEmptyBlocks(zeros);
                    break;
                }

                int begun = length == 0 ? 0 : (bits.ReadFlag() ? 1 : -1) << pass.LowestBit;
                wave = RefineUntil(block, wave, zeros);
                if (wave <= pass.Last)
                {
                    waves[block + JpgBlock.Place(wave)] = (short)begun;
                    wave++;
                }
            }

            if (emptyBlocks > 0)
            {
                RefineUntil(block, wave, JpgBlock.SIZE);
                emptyBlocks--;
            }
        }

        // Passes over so many waves that are still 0, refines the others on the way, and gives the next that is 0.
        private int RefineUntil(int block, int wave, int zeros)
        {
            for (; wave <= pass.Last; wave++)
            {
                int place = block + JpgBlock.Place(wave);
                int value = waves[place];
                if (value == 0)
                {
                    if (zeros-- == 0)
                    {
                        break;
                    }
                }
                else if (bits.ReadFlag())
                {
                    int step = 1 << pass.LowestBit;
                    waves[place] = (short)(value > 0 ? value + step : value - step);
                }
            }

            return wave;
        }
    }
}
