using Overdue.Basics;

namespace Overdue.Sounds
{
    /// <summary>
    /// How long an MP3 lasts. It is a row of frames, and the head of each says how many bytes and how many samples it
    /// has.
    /// </summary>
    internal static class PackedLength
    {
        private const int HEAD_SIZE = 4;

        // The parts of a head, whose first bits are all set.
        private const int MARK = 0xFF;
        private const int MARK_REST = 0xE0;
        private const int VERSION_SHIFT = 3;
        private const int LAYER_SHIFT = 1;
        private const int TWO_BITS = 3;
        private const int DENSITY_SHIFT = 4;
        private const int RATE_SHIFT = 2;
        private const int LONGER_SHIFT = 1;

        // What stands there for the versions and the layer that the game has.
        private const int FIRST_VERSION = 3;
        private const int SECOND_VERSION = 2;
        private const int THIRD_LAYER = 1;

        private const int FIRST_SAMPLES = 1152;
        private const int SECOND_SAMPLES = 576;
        private const int BITS_IN_BYTE = 8;
        private const int THOUSAND = 1000;

        // In kilobits a second; 0 for what stands for none.
        private static readonly int[] FIRST_DENSITIES =
        {
            0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0,
        };

        private static readonly int[] SECOND_DENSITIES =
        {
            0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0,
        };

        // In samples a second.
        private static readonly int[] FIRST_RATES = { 44100, 48000, 32000, 0 };
        private static readonly int[] SECOND_RATES = { 22050, 24000, 16000, 0 };

        /// <summary>The seconds that all its frames last together. What is no frame is passed over.</summary>
        /// <exception cref="System.IO.InvalidDataException">There is no frame in it.</exception>
        public static float Of(byte[] file)
        {
            int rate = 0;
            long samples = 0;
            int at = 0;
            while (at + HEAD_SIZE <= file.Length)
            {
                // Another rate than that of the first frame is none: bytes that only look like a head.
                if (TryHead(file, at, out Head head) && (rate == 0 || head.Rate == rate))
                {
                    rate = head.Rate;
                    samples += head.Samples;
                    at += head.Size;
                }
                else
                {
                    at++;
                }
            }

            FormatGuard.Require(rate != 0, "The file has no frame of an MP3.");
            return (float)(samples / (double)rate);
        }

        private static bool TryHead(byte[] file, int at, out Head head)
        {
            head = default;
            int kind = file[at + 1];
            int form = file[at + 2];
            int version = kind >> VERSION_SHIFT & TWO_BITS;
            if (file[at] != MARK || (kind & MARK_REST) != MARK_REST || (kind >> LAYER_SHIFT & TWO_BITS) != THIRD_LAYER
                || version != FIRST_VERSION && version != SECOND_VERSION)
            {
                return false;
            }

            bool isFirst = version == FIRST_VERSION;
            int density = (isFirst ? FIRST_DENSITIES : SECOND_DENSITIES)[form >> DENSITY_SHIFT];
            int rate = (isFirst ? FIRST_RATES : SECOND_RATES)[form >> RATE_SHIFT & TWO_BITS];
            if (density == 0 || rate == 0)
            {
                return false;
            }

            int samples = isFirst ? FIRST_SAMPLES : SECOND_SAMPLES;
            int size = samples / BITS_IN_BYTE * density * THOUSAND / rate + (form >> LONGER_SHIFT & 1);
            head = new Head(size, samples, rate);
            return true;
        }

        private readonly struct Head
        {
            public Head(int size, int samples, int rate)
            {
                Size = size;
                Samples = samples;
                Rate = rate;
            }

            /// <summary>Of the whole frame, in bytes.</summary>
            public int Size { get; }

            public int Samples { get; }

            public int Rate { get; }
        }
    }
}
