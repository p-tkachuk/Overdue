using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>
    /// The bits of a JPG's packed stretches, the highest of each byte first. A stretch ends at a mark: 0xFF and another
    /// byte that is not 0.
    /// </summary>
    internal sealed class JpgBits
    {
        /// <summary>As many bits as <see cref="Peek"/> gives: a code is never longer.</summary>
        public const int PEEKED = 16;

        public const byte MARK = 0xFF;

        private const int BITS_A_BYTE = 8;
        private const int MOST_KEPT = 64;
        private const int FIRST_RESTART = 0xD0;
        private const int RESTART_COUNT = 8;

        private readonly byte[] file;

        // The lowest bits are those that were read ahead and not taken yet.
        private ulong ahead;
        private int count;
        private int restarts;

        public JpgBits(byte[] file, int start)
        {
            this.file = file;
            Place = start;
        }

        /// <summary>Where the file goes on. Never beyond the mark that ends the stretch.</summary>
        public int Place { get; private set; }

        /// <summary>The next bits without taking them, with zeros behind the last.</summary>
        public int Peek()
        {
            if (count < PEEKED)
            {
                Fill();
            }

            ulong bits = count >= PEEKED ? ahead >> (count - PEEKED) : ahead << (PEEKED - count);
            return (int)(bits & ushort.MaxValue);
        }

        /// <exception cref="InvalidDataException">There are not so many.</exception>
        public void Take(int taken)
        {
            FormatGuard.Require(taken <= count, "A JPG ends before its last pixel.");
            count -= taken;
        }

        /// <summary>Takes a number of this many bits, 16 at most.</summary>
        public int Read(int length)
        {
            int number = Peek() >> (PEEKED - length);
            Take(length);
            return number;
        }

        public bool ReadFlag() => Read(1) != 0;

        /// <summary>Takes a number whose first bit is 0 when it is below 0.</summary>
        public int ReadSigned(int length)
        {
            int number = Read(length);
            bool isNegative = length > 0 && number >> (length - 1) == 0;
            return isNegative ? number - (1 << length) + 1 : number;
        }

        /// <summary>Goes on behind the restart mark that has to come now.</summary>
        public void Restart()
        {
            Fill();
            FormatGuard.Require(count < BITS_A_BYTE, "A JPG has more in a stretch than it needs.");
            while (Place + 1 < file.Length && file[Place] == MARK && file[Place + 1] == MARK)
            {
                Place++;
            }

            int expected = FIRST_RESTART + restarts++ % RESTART_COUNT;
            FormatGuard.Require(
                Place + 1 < file.Length && file[Place] == MARK && file[Place + 1] == expected,
                "A restart mark of a JPG is missing.");
            Place += 2;
            count = 0;
        }

        private void Fill()
        {
            while (count <= MOST_KEPT - BITS_A_BYTE && Place < file.Length)
            {
                byte next = file[Place];
                if (next == MARK)
                {
                    // A 0 behind it says that it is no mark.
                    if (Place + 1 >= file.Length || file[Place + 1] != 0)
                    {
                        return;
                    }

                    Place++;
                }

                Place++;
                ahead = ahead << BITS_A_BYTE | next;
                count += BITS_A_BYTE;
            }
        }
    }
}
