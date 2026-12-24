using System;
using System.Buffers.Binary;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Reads a PCX file: in runs, one byte a pixel, with a palette of 256 colours at its end.</summary>
    internal static class PcxReader
    {
        private const int HEADER_SIZE = 128;

        // Where the header has what.
        private const int VERSION_AT = 1;
        private const int PACKING_AT = 2;
        private const int BITS_AT = 3;
        private const int LEFT_AT = 4;
        private const int TOP_AT = 6;
        private const int RIGHT_AT = 8;
        private const int BOTTOM_AT = 10;
        private const int PLANES_AT = 65;
        private const int ROW_SIZE_AT = 66;

        private const int MARK = 0x0A;
        private const int VERSION = 5;
        private const int RUNS = 1;
        private const int BITS = 8;

        // The palette begins with a mark of its own.
        private const int PALETTE_MARK = 0x0C;
        private const int COLOR_SIZE = 3;
        private const int PALETTE_SIZE = PaletteColors.COUNT * COLOR_SIZE;

        // A byte from this on says how often the one after it is there.
        private const int FIRST_RUN = 0xC0;
        private const int LONGEST_RUN = 0x3F;

        public static StillPicture Read(byte[] file)
        {
            int paletteStart = file.Length - PALETTE_SIZE;
            FormatGuard.Require(paletteStart > HEADER_SIZE, "A PCX is too short for its header and its palette.");
            FormatGuard.Require(
                file[0] == MARK && file[VERSION_AT] == VERSION && file[PACKING_AT] == RUNS && file[BITS_AT] == BITS
                    && file[PLANES_AT] == 1 && file[paletteStart - 1] == PALETTE_MARK,
                "A PCX is none of the game's.");

            int width = ReadNumber(file, RIGHT_AT) - ReadNumber(file, LEFT_AT) + 1;
            int height = ReadNumber(file, BOTTOM_AT) - ReadNumber(file, TOP_AT) + 1;
            int rowSize = ReadNumber(file, ROW_SIZE_AT);
            PictureSize.Require(width, height);
            FormatGuard.Require(rowSize >= width, "A PCX's rows are shorter than its picture is wide.");
            return ReadPalette(file, paletteStart)
                .Color(width, height, Unpack(file, paletteStart - 1, rowSize, width, height));
        }

        // Rows can be longer than the picture is wide. A run may go on in the next row.
        private static byte[] Unpack(byte[] file, int end, int rowSize, int width, int height)
        {
            PictureSize.RequireEnough(end - HEADER_SIZE, LONGEST_RUN, (long)rowSize * (height - 1) + width);
            var numbers = new byte[width * height];
            int source = HEADER_SIZE;
            int row = 0;
            int column = 0;
            while (row < height - 1 || (row == height - 1 && column < width))
            {
                FormatGuard.Require(source < end, "A PCX ends before its last pixel.");
                int value = file[source++];
                int count = 1;
                if (value >= FIRST_RUN)
                {
                    FormatGuard.Require(source < end, "A PCX ends before its last pixel.");
                    count = value & LONGEST_RUN;
                    value = file[source++];
                }

                for (; count > 0 && row < height; count--)
                {
                    if (column < width)
                    {
                        numbers[row * width + column] = (byte)value;
                    }

                    if (++column == rowSize)
                    {
                        column = 0;
                        row++;
                    }
                }
            }

            return numbers;
        }

        private static PaletteColors ReadPalette(byte[] file, int start)
        {
            var palette = new PaletteColors();
            for (int number = 0; number < PaletteColors.COUNT; number++)
            {
                int color = start + number * COLOR_SIZE;
                palette.Set(number, file[color], file[color + 1], file[color + 2]);
            }

            return palette;
        }

        private static int ReadNumber(byte[] file, int at) =>
            BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(at));
    }
}
