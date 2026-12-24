namespace Overdue.Pictures
{
    /// <summary>The colours that a file with a palette has for the numbers of its pixels.</summary>
    internal sealed class PaletteColors
    {
        public const int COUNT = 256;

        // The four bytes of a pixel for each number. A number that the file has no colour for is black.
        private readonly byte[] colors = new byte[COUNT * Picture.PIXEL_SIZE];

        public PaletteColors()
        {
            for (int number = 0; number < COUNT; number++)
            {
                Set(number, 0, 0, 0);
            }
        }

        public void Set(int number, byte red, byte green, byte blue) =>
            Pixel.Put(colors, number * Picture.PIXEL_SIZE, red, green, blue);

        /// <param name="numbers">The number of each pixel, the top row first.</param>
        public StillPicture Color(int width, int height, byte[] numbers)
        {
            var pixels = new byte[numbers.Length * Picture.PIXEL_SIZE];
            for (int pixel = 0; pixel < numbers.Length; pixel++)
            {
                int color = numbers[pixel] * Picture.PIXEL_SIZE;
                int target = pixel * Picture.PIXEL_SIZE;
                pixels[target] = colors[color];
                pixels[target + 1] = colors[color + 1];
                pixels[target + 2] = colors[color + 2];
                pixels[target + Pixel.ALPHA] = byte.MaxValue;
            }

            return new StillPicture(new Picture(width, height, pixels, false, numbers), Channels.Palette);
        }
    }
}
