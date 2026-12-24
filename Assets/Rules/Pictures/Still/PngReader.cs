using System;
using System.Buffers.Binary;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>
    /// Reads a PNG file: 8 bits a channel, not interlaced. Its checksums are not looked at, and neither is what it says
    /// about a colour that is seen through: only a channel of alpha counts.
    /// </summary>
    internal static class PngReader
    {
        // A chunk is its length, its name, its content and a checksum.
        private const int LENGTH_SIZE = 4;
        private const int NAME_SIZE = 4;
        private const int CHECKSUM_SIZE = 4;

        private const string HEADER = "IHDR";
        private const string PALETTE = "PLTE";
        private const string PIXELS = "IDAT";
        private const string END = "IEND";

        private const int COLOR_SIZE = 3;

        // Deflate cannot pack more into a byte.
        private const int MOST_A_BYTE = 1032;

        private static readonly byte[] MARK = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        public static bool IsPng(byte[] file) => file.AsSpan().StartsWith(MARK);

        public static StillPicture Read(byte[] file)
        {
            PngHeader header = null;
            var palette = new PaletteColors();
            bool hasPalette = false;
            using var packed = new MemoryStream();
            string name = string.Empty;
            for (int at = MARK.Length; name != END && at < file.Length;)
            {
                FormatGuard.RequireRange(file.Length, at, LENGTH_SIZE + NAME_SIZE, "A PNG's chunk");
                int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at));
                name = GameText.ENCODING.GetString(file, at + LENGTH_SIZE, NAME_SIZE);
                at += LENGTH_SIZE + NAME_SIZE;
                FormatGuard.RequireRange(file.Length, at, length, "The content of a PNG's chunk");
                FormatGuard.Require(header != null || name == HEADER, "A PNG does not begin with its header.");
                switch (name)
                {
                    case HEADER:
                        header = new PngHeader(file.AsSpan(at, length));
                        break;
                    case PALETTE:
                        ReadPalette(file.AsSpan(at, length), palette);
                        hasPalette = true;
                        break;
                    case PIXELS:
                        packed.Write(file, at, length);
                        break;
                }

                at += length + CHECKSUM_SIZE;
            }

            FormatGuard.Require(header != null, "A PNG has no header.");
            FormatGuard.Require(hasPalette || header.Channels != Channels.Palette, "A PNG has no palette.");
            byte[] samples = Unpack(packed.ToArray(), header);
            return header.Channels == Channels.Palette
                ? palette.Color(header.Width, header.Height, samples)
                : Arrange(samples, header);
        }

        private static void ReadPalette(ReadOnlySpan<byte> content, PaletteColors palette)
        {
            int count = Math.Min(content.Length / COLOR_SIZE, PaletteColors.COUNT);
            for (int number = 0; number < count; number++)
            {
                int color = number * COLOR_SIZE;
                palette.Set(number, content[color], content[color + 1], content[color + 2]);
            }
        }

        private static byte[] Unpack(byte[] packed, PngHeader header)
        {
            int rowSize = header.Width * header.PixelSize;
            int length = (rowSize + 1) * header.Height;
            PictureSize.RequireEnough(packed.Length, MOST_A_BYTE, length);
            return PngRows.Restore(Inflater.InflateZlib(packed, length), rowSize, header.PixelSize);
        }

        private static StillPicture Arrange(byte[] samples, PngHeader header)
        {
            int size = header.PixelSize;
            bool isColor = header.Channels == Channels.Color || header.Channels == Channels.ColorAlpha;
            bool hasAlpha = header.Channels == Channels.GreyAlpha || header.Channels == Channels.ColorAlpha;

            // Of a grey picture the one channel stands for all three colours.
            int green = isColor ? 1 : 0;
            int blue = isColor ? 2 : 0;
            var pixels = new byte[header.Width * header.Height * Picture.PIXEL_SIZE];
            int target = 0;
            for (int source = 0; source < samples.Length; source += size)
            {
                pixels[target] = samples[source];
                pixels[target + 1] = samples[source + green];
                pixels[target + 2] = samples[source + blue];
                pixels[target + Pixel.ALPHA] = hasAlpha ? samples[source + size - 1] : byte.MaxValue;
                target += Picture.PIXEL_SIZE;
            }

            return new StillPicture(
                new Picture(header.Width, header.Height, pixels, hasAlpha), header.Channels);
        }
    }
}
