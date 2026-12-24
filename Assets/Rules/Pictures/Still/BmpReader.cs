using System;
using System.Buffers.Binary;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Reads a BMP file: uncompressed, colours or a palette, the bottom row first.</summary>
    internal static class BmpReader
    {
        // Where the file has what. The second header begins behind the first, with its own size.
        private const int PIXELS_AT = 10;
        private const int HEADER_AT = 14;
        private const int WIDTH_AT = 18;
        private const int HEIGHT_AT = 22;
        private const int BITS_AT = 28;
        private const int PACKING_AT = 30;
        private const int COLOR_COUNT_AT = 46;
        private const int HEADER_SIZE = 40;
        private const int HEADERS_END = HEADER_AT + HEADER_SIZE;

        private const int COLOR_BITS = 24;
        private const int PALETTE_BITS = 8;

        // Blue, green and red, and in the palette a byte that means nothing.
        private const int COLOR_SIZE = 3;
        private const int PALETTE_COLOR_SIZE = 4;

        // Rows are filled up to a multiple of this.
        private const int ROW_STEP = 4;

        public static bool IsBmp(byte[] file) => file.Length >= 2 && file[0] == 'B' && file[1] == 'M';

        public static StillPicture Read(byte[] file)
        {
            FormatGuard.RequireRange(file.Length, 0, HEADERS_END, "The header of a BMP");
            int bits = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(BITS_AT));
            FormatGuard.Require(
                ReadNumber(file, HEADER_AT) == HEADER_SIZE && ReadNumber(file, PACKING_AT) == 0
                    && (bits == COLOR_BITS || bits == PALETTE_BITS),
                $"A BMP with {bits} bits is none of the game's.");

            // A height below 0 means that the top row comes first, which the game's files do not have.
            int width = ReadNumber(file, WIDTH_AT);
            int height = ReadNumber(file, HEIGHT_AT);
            PictureSize.Require(width, height);

            int size = bits == COLOR_BITS ? COLOR_SIZE : 1;
            int start = ReadNumber(file, PIXELS_AT);
            int rowSize = (width * size + ROW_STEP - 1) / ROW_STEP * ROW_STEP;
            FormatGuard.Require(start >= HEADERS_END, "A BMP's pixels begin in its header.");
            FormatGuard.RequireRange(
                file.Length, start, (long)rowSize * (height - 1) + width * size, "A BMP's pixels");
            return bits == COLOR_BITS
                ? ReadColors(file, start, rowSize, width, height)
                : ReadPalette(file, start).Color(width, height, ReadNumbers(file, start, rowSize, width, height));
        }

        private static StillPicture ReadColors(byte[] file, int start, int rowSize, int width, int height)
        {
            var pixels = new byte[width * height * Picture.PIXEL_SIZE];
            int target = 0;
            for (int row = height - 1; row >= 0; row--)
            {
                int source = start + row * rowSize;
                for (int column = 0; column < width; column++)
                {
                    Pixel.Put(pixels, target, file[source + 2], file[source + 1], file[source]);
                    source += COLOR_SIZE;
                    target += Picture.PIXEL_SIZE;
                }
            }

            return new StillPicture(new Picture(width, height, pixels, false), Channels.Color);
        }

        private static byte[] ReadNumbers(byte[] file, int start, int rowSize, int width, int height)
        {
            var numbers = new byte[width * height];
            for (int row = 0; row < height; row++)
            {
                Buffer.BlockCopy(file, start + (height - 1 - row) * rowSize, numbers, row * width, width);
            }

            return numbers;
        }

        // It lies between the headers and the pixels, and may have fewer colours than there are numbers.
        private static PaletteColors ReadPalette(byte[] file, int pixelsStart)
        {
            var palette = new PaletteColors();
            int said = ReadNumber(file, COLOR_COUNT_AT);
            int count = said > 0 ? Math.Min(said, PaletteColors.COUNT) : PaletteColors.COUNT;
            count = Math.Min(count, (pixelsStart - HEADERS_END) / PALETTE_COLOR_SIZE);
            for (int number = 0; number < count; number++)
            {
                int color = HEADERS_END + number * PALETTE_COLOR_SIZE;
                palette.Set(number, file[color + 2], file[color + 1], file[color]);
            }

            return palette;
        }

        private static int ReadNumber(byte[] file, int at) =>
            BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at));
    }
}
