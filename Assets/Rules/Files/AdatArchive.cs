using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>Read-only access to one of the game's ADAT ".dat" archives.</summary>
    public sealed class AdatArchive : IGameArchive
    {
        private const string MAGIC = "ADAT";
        private const int VERSION = 9;
        private const int HEADER_SIZE = 16;
        private const int ENTRY_SIZE = 144;
        private const int NAME_SIZE = 128;

        private readonly string archivePath;
        private readonly Dictionary<string, Entry> entries;

        private AdatArchive(string archivePath, Dictionary<string, Entry> entries)
        {
            this.archivePath = archivePath;
            this.entries = entries;
        }

        public static AdatArchive Open(string archivePath)
        {
            using var stream = File.OpenRead(archivePath);
            FormatGuard.Require(stream.Length >= HEADER_SIZE, $"{archivePath} is too short to be an archive.");
            byte[] header = ReadBlock(stream, 0, HEADER_SIZE);
            FormatGuard.Require(GameText.ReadFixed(header, 0, MAGIC.Length) == MAGIC, $"{archivePath} is not an ADAT archive.");
            int directoryOffset = BitConverter.ToInt32(header, 4);
            int directoryLength = BitConverter.ToInt32(header, 8);
            int version = BitConverter.ToInt32(header, 12);
            FormatGuard.Require(version == VERSION, $"{archivePath} has unsupported version {version}.");
            FormatGuard.Require(directoryLength % ENTRY_SIZE == 0, $"{archivePath} has a malformed directory.");
            FormatGuard.RequireRange(stream.Length, directoryOffset, directoryLength, "Archive directory");

            byte[] directory = ReadBlock(stream, directoryOffset, directoryLength);
            return new AdatArchive(archivePath, ParseDirectory(directory, stream.Length));
        }

        /// <summary>Entry names relative to the archive, with forward slashes, for example "bricks/01comp.tga".</summary>
        public IEnumerable<string> EntryNames => entries.Keys;

        public bool TryRead(string name, out byte[] data)
        {
            if (!entries.TryGetValue(name, out Entry entry))
            {
                data = null;
                return false;
            }

            using var stream = File.OpenRead(archivePath);
            byte[] stored = ReadBlock(stream, entry.Offset, entry.StoredSize);
            data = entry.IsCompressed ? ZlibInflater.Inflate(stored, entry.Size) : stored;
            return true;
        }

        /// <summary>
        /// Reads the entries that <paramref name="wanted"/> picks, in the order they lie in the file, through one
        /// open stream, and hands each over unpacked. Stops early when <paramref name="stop"/> is cancelled. O(size of
        /// the entries read).
        /// </summary>
        public void ReadEach(Func<string, bool> wanted, Action<string, byte[]> take, CancellationToken stop)
        {
            using var stream = File.OpenRead(archivePath);
            foreach (KeyValuePair<string, Entry> named in entries.OrderBy(pair => pair.Value.Offset))
            {
                if (stop.IsCancellationRequested)
                {
                    return;
                }

                if (wanted(named.Key))
                {
                    Entry entry = named.Value;
                    byte[] stored = ReadBlock(stream, entry.Offset, entry.StoredSize);
                    take(named.Key, entry.IsCompressed ? ZlibInflater.Inflate(stored, entry.Size) : stored);
                }
            }
        }

        private static Dictionary<string, Entry> ParseDirectory(byte[] directory, long archiveLength)
        {
            var parsed = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            for (int position = 0; position < directory.Length; position += ENTRY_SIZE)
            {
                string name = GameText.ReadFixed(directory, position, NAME_SIZE).Replace('\\', '/');
                int offset = BitConverter.ToInt32(directory, position + NAME_SIZE);
                int size = BitConverter.ToInt32(directory, position + NAME_SIZE + 4);
                int packedSize = BitConverter.ToInt32(directory, position + NAME_SIZE + 8);
                var entry = new Entry(offset, size, packedSize);
                ArchiveData.RequirePlausibleSize(name, size);
                FormatGuard.RequireRange(archiveLength, offset, entry.StoredSize, $"Entry {name}");
                parsed[name] = entry;
            }

            return parsed;
        }

        private static byte[] ReadBlock(Stream stream, long offset, int length)
        {
            var block = new byte[length];
            stream.Seek(offset, SeekOrigin.Begin);
            FormatGuard.Require(ArchiveData.Fill(stream, block) == length, "Archive ended unexpectedly.");
            return block;
        }

        private readonly struct Entry
        {
            public Entry(int offset, int size, int packedSize)
            {
                Offset = offset;
                Size = size;
                PackedSize = packedSize;
            }

            public int Offset { get; }
            public int Size { get; }
            private int PackedSize { get; }
            public bool IsCompressed => PackedSize != 0;
            public int StoredSize => IsCompressed ? PackedSize : Size;
        }
    }
}
