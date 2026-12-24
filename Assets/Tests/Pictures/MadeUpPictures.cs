using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>Makes picture files of the kinds that the game has.</summary>
    internal static class MadeUpPictures
    {
        public const int GREY = 0;
        public const int COLOR = 2;
        public const int PALETTE = 3;
        public const int GREY_ALPHA = 4;
        public const int COLOR_ALPHA = 6;

        private const int LONGEST_RUN = 63;

        public static byte[] Text(string text) => Encoding.GetEncoding(28591).GetBytes(text);

        public static byte[] Repeat(int count, params int[] pixel) =>
            Enumerable.Range(0, count).SelectMany(_ => pixel).Select(value => (byte)value).ToArray();

        /// <param name="samples">The channels of each pixel, the top row first.</param>
        /// <param name="filterOf">The row filter of each row; none if left out.</param>
        public static byte[] Png(
            int width, int height, int kind, byte[] samples, byte[] palette = null, Func<int, int> filterOf = null)
        {
            int pixelSize = samples.Length / (width * height);
            var rows = new MemoryStream();
            for (int row = 0; row < height; row++)
            {
                int filter = filterOf?.Invoke(row) ?? 0;
                rows.WriteByte((byte)filter);
                for (int column = 0; column < width * pixelSize; column++)
                {
                    int Before(int up, int left) => row < up || column < left * pixelSize
                        ? 0
                        : samples[(row - up) * width * pixelSize + column - left * pixelSize];
                    rows.WriteByte((byte)(Before(0, 0) - Guess(filter, Before(0, 1), Before(1, 0), Before(1, 1))));
                }
            }

            var file = new MemoryStream();
            file.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
            WriteChunk(file, "IHDR", BigEndian(width).Concat(BigEndian(height))
                .Concat(new byte[] { 8, (byte)kind, 0, 0, 0 }).ToArray());
            WriteChunk(file, "gAMA", BigEndian(45455));
            if (palette != null)
            {
                WriteChunk(file, "PLTE", palette);
            }

            // In two pieces, as most programs write long ones.
            byte[] packed = Pack(rows.ToArray());
            WriteChunk(file, "IDAT", packed.Take(packed.Length / 2).ToArray());
            WriteChunk(file, "IDAT", packed.Skip(packed.Length / 2).ToArray());
            WriteChunk(file, "IEND", new byte[0]);
            return file.ToArray();
        }

        /// <param name="body">What follows the header.</param>
        public static byte[] Tga(int kind, int width, int height, int bits, params int[] body)
        {
            var file = new byte[18 + body.Length];
            file[2] = (byte)kind;
            BitConverter.GetBytes((ushort)width).CopyTo(file, 12);
            BitConverter.GetBytes((ushort)height).CopyTo(file, 14);
            file[16] = (byte)bits;
            file[17] = (byte)(bits == 32 ? 8 : 0);
            body.Select(value => (byte)value).ToArray().CopyTo(file, 18);
            return file;
        }

        /// <param name="palette">Blue, green, red and nothing for each colour; null for 24 bits.</param>
        /// <param name="rows">The rows as the file has them: the bottom one first, padded to four bytes.</param>
        public static byte[] Bmp(int width, int height, byte[] palette, params int[] rows)
        {
            int start = 54 + (palette?.Length ?? 0);
            var file = new MemoryStream();
            var writer = new BinaryWriter(file);
            writer.Write(Text("BM"));
            writer.Write(start + rows.Length);
            writer.Write(0);
            writer.Write(start);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((short)1);
            writer.Write((short)(palette == null ? 24 : 8));
            writer.Write(new byte[16]);
            writer.Write((palette?.Length ?? 0) / 4);
            writer.Write(0);
            writer.Write(palette ?? new byte[0]);
            writer.Write(rows.Select(value => (byte)value).ToArray());
            return file.ToArray();
        }

        /// <param name="numbers">The colours' numbers, the top row first.</param>
        /// <param name="palette">Red, green and blue of the first colours; the others are black.</param>
        /// <param name="padding">Bytes behind each row that are not to be seen.</param>
        public static byte[] Pcx(int width, int height, byte[] numbers, byte[] palette, int padding = 0)
        {
            var file = new MemoryStream();
            var writer = new BinaryWriter(file);
            writer.Write(new byte[] { 0x0A, 5, 1, 8 });
            writer.Write(new[] { 0, 0, (width - 1) & 0xFFFF, (height - 1) & 0xFFFF }
                .SelectMany(value => BitConverter.GetBytes((ushort)value)).ToArray());
            writer.Write(new byte[65 - 12]);
            writer.Write((byte)1);
            writer.Write((ushort)(width + padding));
            writer.Write(new byte[128 - 68]);
            for (int row = 0; row < height; row++)
            {
                byte[] line = numbers.Skip(row * width).Take(width)
                    .Concat(Enumerable.Repeat((byte)77, padding)).ToArray();
                for (int at = 0; at < line.Length;)
                {
                    int run = line.Skip(at).TakeWhile(value => value == line[at]).Take(LONGEST_RUN).Count();
                    if (run > 1 || line[at] >= 0xC0)
                    {
                        writer.Write((byte)(0xC0 | run));
                    }

                    writer.Write(line[at]);
                    at += run;
                }
            }

            writer.Write((byte)0x0C);
            writer.Write(palette.Concat(new byte[768 - palette.Length]).ToArray());
            return file.ToArray();
        }

        private static int Guess(int filter, int left, int above, int corner)
        {
            switch (filter)
            {
                case 1:
                    return left;
                case 2:
                    return above;
                case 3:
                    return (left + above) / 2;
                case 4:
                    int guess = left + above - corner;
                    int[] near = { left, above, corner };
                    return near.OrderBy(value => Math.Abs(guess - value)).First();
                default:
                    return 0;
            }
        }

        private static void WriteChunk(Stream file, string name, byte[] content)
        {
            byte[] named = Text(name).Concat(content).ToArray();
            file.Write(BigEndian(content.Length), 0, 4);
            file.Write(named, 0, named.Length);
            file.Write(BigEndian(unchecked((int)Checksum(named))), 0, 4);
        }

        private static uint Checksum(byte[] data)
        {
            uint sum = uint.MaxValue;
            foreach (byte value in data)
            {
                sum ^= value;
                for (int bit = 0; bit < 8; bit++)
                {
                    sum = (sum & 1) != 0 ? (sum >> 1) ^ 0xEDB88320 : sum >> 1;
                }
            }

            return ~sum;
        }

        // Zlib: a head of two bytes, the packed bytes, and a checksum.
        private static byte[] Pack(byte[] content)
        {
            var packed = new MemoryStream();
            packed.Write(new byte[] { 0x78, 0x9C }, 0, 2);
            using (var deflate = new DeflateStream(packed, CompressionMode.Compress, true))
            {
                deflate.Write(content, 0, content.Length);
            }

            uint low = 1;
            uint high = 0;
            foreach (byte value in content)
            {
                low = (low + value) % 65521;
                high = (high + low) % 65521;
            }

            packed.Write(BigEndian(unchecked((int)(high << 16 | low))), 0, 4);
            return packed.ToArray();
        }

        private static byte[] BigEndian(int value) =>
            new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value };
    }
}
