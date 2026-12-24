using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>Read-only access to one of the game's "anox*.zip" patch archives.</summary>
    public sealed class ZipGameArchive : IGameArchive
    {
        // An entry's own head: a mark, numbers, and two texts of any length, behind which its content lies.
        private const uint HEAD_MARK = 0x04034B50;
        private const int HEAD_SIZE = 30;
        private const int HEAD_NAME_LENGTH = 26;
        private const int HEAD_EXTRA_LENGTH = 28;

        private const int STORED = 0;
        private const int DEFLATED = 8;

        /// <summary>The flag of an entry with a password.</summary>
        private const int LOCKED_FLAG = 1;

        private readonly string archivePath;
        private readonly Dictionary<string, ZipEntry> entries;

        private ZipGameArchive(string archivePath, Dictionary<string, ZipEntry> entries)
        {
            this.archivePath = archivePath;
            this.entries = entries;
        }

        public static ZipGameArchive Open(string archivePath)
        {
            using var stream = File.OpenRead(archivePath);
            var entries = new Dictionary<string, ZipEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipEntry entry in ZipDirectory.Read(stream))
            {
                string name = entry.Name.Replace('\\', '/');
                bool isFolder = name.EndsWith("/", StringComparison.Ordinal);
                if (!isFolder)
                {
                    ArchiveData.RequirePlausibleSize(name, entry.Size);
                    ArchiveData.RequirePlausibleSize(name, entry.StoredSize);
                    entries[name] = entry;
                }
            }

            return new ZipGameArchive(archivePath, entries);
        }

        public IEnumerable<string> EntryNames => entries.Keys;

        public bool TryRead(string name, out byte[] data)
        {
            if (!entries.TryGetValue(name, out ZipEntry entry))
            {
                data = null;
                return false;
            }

            FormatGuard.Require(
                (entry.Method == STORED || entry.Method == DEFLATED) && (entry.Flags & LOCKED_FLAG) == 0,
                $"Entry {name} is packed in a way that is not known.");
            byte[] stored = ReadStored(entry);
            data = entry.Method == DEFLATED ? Inflater.Inflate(stored, 0, (int)entry.Size) : stored;
            FormatGuard.Require(
                data.Length == entry.Size, $"Entry {name} has {data.Length} bytes, expected {entry.Size}.");
            return true;
        }

        private byte[] ReadStored(ZipEntry entry)
        {
            using var stream = File.OpenRead(archivePath);
            FormatGuard.RequireRange(stream.Length, entry.Head, HEAD_SIZE, $"The head of entry {entry.Name}");
            byte[] head = ArchiveData.ReadBlock(stream, entry.Head, HEAD_SIZE);
            FormatGuard.Require(BitConverter.ToUInt32(head, 0) == HEAD_MARK, $"Entry {entry.Name} has no head.");
            long begin = entry.Head + HEAD_SIZE + BitConverter.ToUInt16(head, HEAD_NAME_LENGTH)
                + BitConverter.ToUInt16(head, HEAD_EXTRA_LENGTH);
            FormatGuard.RequireRange(stream.Length, begin, entry.StoredSize, $"Entry {entry.Name}");
            return ArchiveData.ReadBlock(stream, begin, (int)entry.StoredSize);
        }
    }
}
