using System.IO;
using System.IO.Compression;

namespace Overdue.Basics
{
    /// <summary>Unpacks data of the game's files: archives, and pictures.</summary>
    public static class Inflater
    {
        private const int ZLIB_HEADER_SIZE = 2;
        private const int COMPRESSION_METHOD_MASK = 0x0F;
        private const int DEFLATE_METHOD = 8;

        /// <summary>
        /// Unpacks a zlib stream. Unity's .NET profile only offers raw deflate, so the header is skipped here.
        /// </summary>
        /// <exception cref="InvalidDataException">It is broken.</exception>
        public static byte[] InflateZlib(byte[] packed, int expectedSize)
        {
            FormatGuard.Require(
                packed.Length > ZLIB_HEADER_SIZE && (packed[0] & COMPRESSION_METHOD_MASK) == DEFLATE_METHOD,
                "Packed data is not a zlib stream.");
            return Inflate(packed, ZLIB_HEADER_SIZE, expectedSize);
        }

        /// <summary>Unpacks a raw deflate stream that begins at a place in the data.</summary>
        /// <exception cref="InvalidDataException">It is broken.</exception>
        public static byte[] Inflate(byte[] packed, int start, int expectedSize)
        {
            var output = new byte[expectedSize];
            using var source = new MemoryStream(packed, start, packed.Length - start);
            using var inflater = new DeflateStream(source, CompressionMode.Decompress);
            int total;
            try
            {
                total = Streams.Fill(inflater, output);
            }
            catch (IOException error)
            {
                // Unity's .NET says it so. All is in memory, so it cannot be the disk.
                throw new InvalidDataException($"Packed data is broken: {error.Message}", error);
            }

            FormatGuard.Require(total == expectedSize, $"Data unpacked to {total} bytes, expected {expectedSize}.");
            return output;
        }
    }
}
