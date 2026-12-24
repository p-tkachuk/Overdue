using System.IO;
using System.IO.Compression;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>Unpacks zlib streams. Unity's .NET profile only offers raw deflate, so the header is skipped here.</summary>
    internal static class ZlibInflater
    {
        private const int HEADER_SIZE = 2;
        private const int COMPRESSION_METHOD_MASK = 0x0F;
        private const int DEFLATE_METHOD = 8;

        public static byte[] Inflate(byte[] compressed, int expectedSize)
        {
            FormatGuard.Require(
                compressed.Length > HEADER_SIZE && (compressed[0] & COMPRESSION_METHOD_MASK) == DEFLATE_METHOD,
                "Compressed entry is not a zlib stream.");

            var output = new byte[expectedSize];
            using var source = new MemoryStream(compressed, HEADER_SIZE, compressed.Length - HEADER_SIZE);
            using var inflater = new DeflateStream(source, CompressionMode.Decompress);
            int total = ArchiveData.Fill(inflater, output);
            FormatGuard.Require(total == expectedSize, $"Entry unpacked to {total} bytes, expected {expectedSize}.");
            return output;
        }
    }
}
