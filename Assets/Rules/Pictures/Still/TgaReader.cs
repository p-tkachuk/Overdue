using System;
using System.Buffers.Binary;
using Overdue.Basics;
using static Overdue.Pictures.TgaFormat;

namespace Overdue.Pictures
{
    /// <summary>Reads a TGA file: colours with or without alpha, plain or in runs, the bottom row first.</summary>
    internal static class TgaReader
    {
        private const int BITS_A_BYTE = 8;

        // The first byte of a stretch: whether it is one pixel again and again, and for how many pixels less one.
        private const int IS_RUN = 0x80;
        private const int LENGTH_MASK = 0x7F;

        private const string CUT_OFF = "A TGA ends before its last pixel.";

        public static StillPicture Read(byte[] file)
        {
            FormatGuard.RequireRange(file.Length, 0, HEADER_SIZE, "The header of a TGA");
            int kind = file[KIND_AT];
            int bits = file[BITS_AT];
            FormatGuard.Require(
                (kind == PLAIN_COLOR || kind == PACKED_COLOR) && (bits == COLOR_BITS || bits == COLOR_ALPHA_BITS)
                    && file[PALETTE_KIND_AT] == NO_PALETTE && (file[ORDER_AT] & OTHER_ORDER) == 0,
                $"A TGA of kind {kind} with {bits} bits is none of the game's.");
            int width = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(WIDTH_AT));
            int height = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(HEIGHT_AT));
            PictureSize.Require(width, height);

            int start = HEADER_SIZE + file[REMARK_LENGTH_AT];
            int size = bits / BITS_A_BYTE;
            int length = width * height * size;
            if (kind == PACKED_COLOR)
            {
                file = Unpack(file, start, size, length);
                start = 0;
            }

            FormatGuard.RequireRange(file.Length, start, length, "A TGA's pixels");
            bool hasAlpha = bits == COLOR_ALPHA_BITS;
            byte[] pixels = Arrange(file, start, width, height, size);
            return new StillPicture(
                new Picture(width, height, pixels, hasAlpha), hasAlpha ? Channels.ColorAlpha : Channels.Color);
        }

        // Runs go on from row to row. What a last one has beyond the picture is left out.
        private static byte[] Unpack(byte[] file, int source, int size, int length)
        {
            PictureSize.RequireEnough(file.Length, LENGTH_MASK + 1, length / size);
            var plain = new byte[length];
            int target = 0;
            while (target < length)
            {
                FormatGuard.Require(source + size < file.Length, CUT_OFF);
                int head = file[source++];
                int count = Math.Min(((head & LENGTH_MASK) + 1) * size, length - target);
                if ((head & IS_RUN) != 0)
                {
                    Repeat(plain, target, file, source, size, count);
                    source += size;
                }
                else
                {
                    FormatGuard.Require(source + count <= file.Length, CUT_OFF);
                    Buffer.BlockCopy(file, source, plain, target, count);
                    source += count;
                }

                target += count;
            }

            return plain;
        }

        // Copies what is there already, twice as much each time.
        private static void Repeat(byte[] plain, int target, byte[] file, int source, int size, int count)
        {
            Buffer.BlockCopy(file, source, plain, target, size);
            for (int done = size; done < count; done *= 2)
            {
                Buffer.BlockCopy(plain, target, plain, target + done, Math.Min(done, count - done));
            }
        }

        // From blue, green, red and perhaps alpha, the bottom row first.
        private static byte[] Arrange(byte[] file, int source, int width, int height, int size)
        {
            var pixels = new byte[width * height * Picture.PIXEL_SIZE];
            int rowSize = width * Picture.PIXEL_SIZE;
            for (int row = height - 1; row >= 0; row--)
            {
                int end = (row + 1) * rowSize;
                if (size == Picture.PIXEL_SIZE)
                {
                    ArrangeWithAlpha(file, source, pixels, end - rowSize, end);
                }
                else
                {
                    ArrangeSolid(file, source, pixels, end - rowSize, end);
                }

                source += width * size;
            }

            return pixels;
        }

        private static void ArrangeWithAlpha(byte[] file, int source, byte[] pixels, int target, int end)
        {
            Buffer.BlockCopy(file, source, pixels, target, end - target);
            for (; target < end; target += Picture.PIXEL_SIZE)
            {
                byte blue = pixels[target];
                pixels[target] = pixels[target + 2];
                pixels[target + 2] = blue;
            }
        }

        private static void ArrangeSolid(byte[] file, int source, byte[] pixels, int target, int end)
        {
            for (; target < end; target += Picture.PIXEL_SIZE)
            {
                pixels[target] = file[source + 2];
                pixels[target + 1] = file[source + 1];
                pixels[target + 2] = file[source];
                pixels[target + Pixel.ALPHA] = byte.MaxValue;
                source += COLOR_SIZE;
            }
        }
    }
}
