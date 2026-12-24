using System.IO;

namespace Overdue.Pictures
{
    /// <summary>Makes noise from the settings of its file.</summary>
    internal static class NoiseReader
    {
        private const string IS_SMOOTH = "bilinear";

        /// <exception cref="InvalidDataException">It cannot be read.</exception>
        public static Picture Read(Settings head, int width, int height)
        {
            Channels channels = PixelKind.Read(head, Channels.Grey);
            bool hasAlpha = PixelKind.HasAlpha(channels);
            byte[] first = PixelKind.Black(width, height, hasAlpha);
            var movement = new Noise(channels, first, head.Is(IS_SMOOTH, false));
            return new Picture(width, height, first, hasAlpha, null, movement);
        }
    }
}
