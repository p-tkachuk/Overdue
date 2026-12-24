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

        /// <summary>Reads until the buffer is full or the stream ends, and returns the number of bytes read.</summary>
        public static int Fill(Stream stream, byte[] buffer)
        {
            int total = 0;
            int read;
            while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
            {
                total += read;
            }

            return total;
        }
    }
}
