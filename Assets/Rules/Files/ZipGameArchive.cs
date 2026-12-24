using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>Read-only access to one of the game's "anox*.zip" patch archives.</summary>
    public sealed class ZipGameArchive : IGameArchive
    {
        private readonly string archivePath;
        // From the name used for lookups to the name exactly as the zip stores it.
        private readonly Dictionary<string, string> storedNames;

        private ZipGameArchive(string archivePath, Dictionary<string, string> storedNames)
        {
            this.archivePath = archivePath;
            this.storedNames = storedNames;
        }

        public static ZipGameArchive Open(string archivePath)
        {
            using var stream = File.OpenRead(archivePath);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            var storedNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                bool isFolder = name.EndsWith("/", StringComparison.Ordinal);
                if (!isFolder)
                {
                    ArchiveData.RequirePlausibleSize(name, entry.Length);
                    storedNames[name] = entry.FullName;
                }
            }

            return new ZipGameArchive(archivePath, storedNames);
        }

        public IEnumerable<string> EntryNames => storedNames.Keys;

        public bool TryRead(string name, out byte[] data)
        {
            if (!storedNames.TryGetValue(name, out string storedName))
            {
                data = null;
                return false;
            }

            using var stream = File.OpenRead(archivePath);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            data = Unpack(zip.GetEntry(storedName));
            return true;
        }

        private static byte[] Unpack(ZipArchiveEntry entry)
        {
            var data = new byte[entry.Length];
            using Stream content = entry.Open();
            int unpacked = ArchiveData.Fill(content, data);
            FormatGuard.Require(unpacked == data.Length,
                $"Entry {entry.FullName} unpacked to {unpacked} bytes, expected {data.Length}.");
            return data;
        }
    }
}
