using System.IO;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>Checks and reads that every archive format needs for its entries.</summary>
    internal static class ArchiveData
    {
        private const int MAX_ENTRY_SIZE = 256 * 1024 * 1024;

        public static void RequirePlausibleSize(string entryName, long size) =>
            FormatGuard.Require(size >= 0 && size <= MAX_ENTRY_SIZE, $"Entry {entryName} has implausible size {size}.");

        /// <summary>Reads a stretch of an archive.</summary>
        /// <exception cref="InvalidDataException">The archive ends before it.</exception>
        public static byte[] ReadBlock(Stream stream, long offset, int length)
        {
            var block = new byte[length];
            stream.Seek(offset, SeekOrigin.Begin);
            FormatGuard.Require(Streams.Fill(stream, block) == length, "Archive ended unexpectedly.");
            return block;
        }
    }
}
