using System.Numerics;

namespace Overdue.Scenes
{
    /// <summary>Colours that scripts write as one number, with eight bits for each part.</summary>
    internal static class ColorCodes
    {
        private const int BITS = 8;
        private const int FULL = 255;
        private const int DIGIT_BITS = 4;
        private const int FIRST_LETTER = 10;

        /// <summary>A colour with red in the lowest bits, then green, then blue.</summary>
        public static Vector3 RedLowest(long code) =>
            new Vector3(Part(code, 0), Part(code, BITS), Part(code, 2 * BITS));

        /// <summary>
        /// A colour written in base 16, with alpha in the lowest bits, before that blue, green and red. It is read up
        /// to the first sign that is no digit, and of a longer one the end counts.
        /// </summary>
        public static Vector4 AlphaLowest(string digits)
        {
            uint code = 0;
            foreach (char sign in digits)
            {
                int digit = DigitOf(sign);
                if (digit < 0)
                {
                    break;
                }

                code = (code << DIGIT_BITS) | (uint)digit;
            }

            const int GREEN = 2 * BITS;
            return new Vector4(Part(code, GREEN + BITS), Part(code, GREEN), Part(code, BITS), Part(code, 0));
        }

        private static float Part(long code, int shift) => ((code >> shift) & FULL) / (float)FULL;

        private static int DigitOf(char sign) =>
            sign >= '0' && sign <= '9' ? sign - '0'
                : sign >= 'a' && sign <= 'f' ? sign - 'a' + FIRST_LETTER
                : sign >= 'A' && sign <= 'F' ? sign - 'A' + FIRST_LETTER : -1;
    }
}
