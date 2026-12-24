using System;
using System.Buffers.Binary;
using static Overdue.Pictures.TgaFormat;

namespace Overdue.Pictures
{
    /// <summary>Writes a picture as the plain TGA that the original game reads.</summary>
    internal static class TgaWriter
    {
        /// <summary>Its alpha is left out.</summary>
        public static byte[] Write(Picture picture)
        {
            var file = new byte[HEADER_SIZE + picture.Width * picture.Height * COLOR_SIZE];
            file[KIND_AT] = PLAIN_COLOR;
            BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(WIDTH_AT), (ushort)picture.Width);
            BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(HEIGHT_AT), (ushort)picture.Height);
            file[BITS_AT] = COLOR_BITS;

            byte[] pixels = picture.Pixels;
            int target = HEADER_SIZE;
            int rowSize = picture.Width * Picture.PIXEL_SIZE;
            for (int row = picture.Height - 1; row >= 0; row--)
            {
                int end = (row + 1) * rowSize;
                for (int source = row * rowSize; source < end; source += Picture.PIXEL_SIZE)
                {
                    file[target] = pixels[source + 2];
                    file[target + 1] = pixels[source + 1];
                    file[target + 2] = pixels[source];
                    target += COLOR_SIZE;
                }
            }

            return file;
        }
    }
}
