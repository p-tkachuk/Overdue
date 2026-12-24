using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>What the file of a moving picture says that its pixels consist of.</summary>
    internal static class PixelKind
    {
        private const string KEY = "colortype";

        /// <exception cref="InvalidDataException">It is left out, or is none of the four kinds.</exception>
        public static Channels Read(Settings head) => Check(head.Whole(KEY));

        /// <param name="usual">What counts when it is left out.</param>
        /// <exception cref="InvalidDataException">It is none of the four kinds.</exception>
        public static Channels Read(Settings head, Channels usual) => Check(head.Whole(KEY, (int)usual));

        public static bool HasAlpha(Channels channels) =>
            channels == Channels.GreyAlpha || channels == Channels.ColorAlpha;

        /// <summary>Pixels that are black, and see-through if they have alpha.</summary>
        public static byte[] Black(int width, int height, bool hasAlpha)
        {
            var pixels = new byte[width * height * Picture.PIXEL_SIZE];
            for (int at = Pixel.ALPHA; !hasAlpha && at < pixels.Length; at += Picture.PIXEL_SIZE)
            {
                pixels[at] = byte.MaxValue;
            }

            return pixels;
        }

        private static Channels Check(int value)
        {
            FormatGuard.Require(
                value >= (int)Channels.Grey && value <= (int)Channels.ColorAlpha, $"There is no {KEY} {value}.");
            return (Channels)value;
        }
    }
}
