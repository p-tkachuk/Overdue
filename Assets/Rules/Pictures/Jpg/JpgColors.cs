using System;
using System.Text;

namespace Overdue.Pictures
{
    /// <summary>
    /// What the three colours of a JPG mean. Nearly always they are the brightness, and how far blue and red are from
    /// it; some programs store red, green and blue as they are, and say so.
    /// </summary>
    internal sealed class JpgColors
    {
        // How much of the blue and the red difference goes into each colour, with 16 bits behind the point.
        private const int FACTOR_BITS = 16;
        private const int HALF = 1 << (FACTOR_BITS - 1);
        private const double ROUNDING = 0.5;
        private const int RED_IN_RED = (int)(1.402 * (1 << FACTOR_BITS) + ROUNDING);
        private const int BLUE_IN_BLUE = (int)(1.772 * (1 << FACTOR_BITS) + ROUNDING);
        private const int BLUE_IN_GREEN = (int)(0.34414 * (1 << FACTOR_BITS) + ROUNDING);
        private const int RED_IN_GREEN = (int)(0.71414 * (1 << FACTOR_BITS) + ROUNDING);

        // A difference of nothing.
        private const int MIDDLE = 128;

        // The remark of Adobe's programs: its name, and at this place what the colours mean.
        private const int ADOBE_MEANING_AT = 11;
        private const int ADOBE_AS_THEY_ARE = 0;

        private bool hasUsualRemark;
        private bool hasAdobeRemark;
        private bool isAsTheyAre;

        /// <summary>Notes the remark of the usual kind of JPG, whose colours have the usual meaning.</summary>
        public void ReadUsualRemark(ReadOnlySpan<byte> content) =>
            hasUsualRemark |= content.StartsWith(Encoding.ASCII.GetBytes("JFIF"));

        /// <summary>Notes the remark of Adobe's programs.</summary>
        public void ReadAdobeRemark(ReadOnlySpan<byte> content)
        {
            if (content.Length > ADOBE_MEANING_AT && content.StartsWith(Encoding.ASCII.GetBytes("Adobe")))
            {
                hasAdobeRemark = true;
                isAsTheyAre = content[ADOBE_MEANING_AT] == ADOBE_AS_THEY_ARE;
            }
        }

        /// <summary>Turns the values of each pixel into red, green and blue, and makes all pixels solid.</summary>
        public void Convert(JpgFrame frame, byte[] pixels)
        {
            bool isConverted = hasUsualRemark || (hasAdobeRemark ? !isAsTheyAre : !IsNamedRedGreenBlue(frame));
            for (int at = 0; at < pixels.Length; at += Picture.PIXEL_SIZE)
            {
                pixels[at + Pixel.ALPHA] = byte.MaxValue;
                if (isConverted)
                {
                    ConvertPixel(pixels, at);
                }
            }
        }

        private static void ConvertPixel(byte[] pixels, int at)
        {
            int brightness = (pixels[at] << FACTOR_BITS) + HALF;
            int blue = pixels[at + 1] - MIDDLE;
            int red = pixels[at + 2] - MIDDLE;
            pixels[at] = Limit(brightness + red * RED_IN_RED);
            pixels[at + 1] = Limit(brightness - blue * BLUE_IN_GREEN - red * RED_IN_GREEN);
            pixels[at + 2] = Limit(brightness + blue * BLUE_IN_BLUE);
        }

        private static byte Limit(int value) => (byte)Math.Clamp(value >> FACTOR_BITS, 0, byte.MaxValue);

        private static bool IsNamedRedGreenBlue(JpgFrame frame) =>
            frame.Components[0].Name == 'R' && frame.Components[1].Name == 'G' && frame.Components[2].Name == 'B';
    }
}
