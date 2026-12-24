using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>A file in a zip, as the zip's directory tells of it.</summary>
    internal readonly struct ZipEntry
    {
        public ZipEntry(string name, int flags, int method, long storedSize, long size, long head)
        {
            Name = name;
            Flags = flags;
            Method = method;
            StoredSize = storedSize;
            Size = size;
            Head = head;
        }

        public string Name { get; }

        public int Flags { get; }

        /// <summary>How it is packed.</summary>
        public int Method { get; }

        public long StoredSize { get; }

        public long Size { get; }

        /// <summary>Where its own head begins, which lies before its content.</summary>
        public long Head { get; }
    }

    /// <summary>
    /// Reads the directory at the end of a zip. .NET's own reader does not say where an entry lies, and would read the
    /// whole directory again for every file.
    /// </summary>
    internal static class ZipDirectory
    {
        // The end of the zip: a mark, where the directory is, and a remark of any length.
        private const uint END_MARK = 0x06054B50;
        private const int END_SIZE = 22;
        private const int END_COUNT = 10;
        private const int END_DIRECTORY_SIZE = 12;
        private const int END_DIRECTORY = 16;
        private const int LONGEST_REMARK = ushort.MaxValue;

        // An entry in the directory: a mark, numbers, and three texts of any length, the first of which is the name.
        private const uint ENTRY_MARK = 0x02014B50;
        private const int ENTRY_SIZE = 46;
        private const int ENTRY_FLAGS = 8;
        private const int ENTRY_METHOD = 10;
        private const int ENTRY_STORED_SIZE = 20;
        private const int ENTRY_CONTENT_SIZE = 24;
        private const int ENTRY_NAME_LENGTH = 28;
        private const int ENTRY_EXTRA_LENGTH = 30;
        private const int ENTRY_REMARK_LENGTH = 32;
        private const int ENTRY_HEAD = 42;

        /// <summary>The flag of an entry whose name is in UTF-8.</summary>
        private const int UTF_8_FLAG = 0x800;

        /// <exception cref="InvalidDataException">It is no zip, or a broken one.</exception>
        public static List<ZipEntry> Read(Stream zip)
        {
            int tailLength = (int)Math.Min(zip.Length, END_SIZE + LONGEST_REMARK);
            byte[] tail = ArchiveData.ReadBlock(zip, zip.Length - tailLength, tailLength);
            int end = EndIn(tail);
            int count = BitConverter.ToUInt16(tail, end + END_COUNT);
            long size = BitConverter.ToUInt32(tail, end + END_DIRECTORY_SIZE);
            long begin = BitConverter.ToUInt32(tail, end + END_DIRECTORY);
            FormatGuard.RequireRange(zip.Length, begin, size, "The zip's directory");
            ArchiveData.RequirePlausibleSize("directory", size);

            byte[] directory = ArchiveData.ReadBlock(zip, begin, (int)size);
            var entries = new List<ZipEntry>(count);
            int position = 0;
            for (int index = 0; index < count; index++)
            {
                entries.Add(EntryAt(directory, ref position));
            }

            return entries;
        }

        /// <summary>Where the end's mark lies, which is looked for from behind, as the remark may be any text.</summary>
        private static int EndIn(byte[] tail)
        {
            for (int position = tail.Length - END_SIZE; position >= 0; position--)
            {
                if (BitConverter.ToUInt32(tail, position) == END_MARK)
                {
                    return position;
                }
            }

            throw new InvalidDataException("It has no directory of a zip.");
        }

        private static ZipEntry EntryAt(byte[] directory, ref int position)
        {
            FormatGuard.RequireRange(directory.Length, position, ENTRY_SIZE, "An entry of the zip's directory");
            FormatGuard.Require(
                BitConverter.ToUInt32(directory, position) == ENTRY_MARK, "The zip's directory is malformed.");
            int flags = BitConverter.ToUInt16(directory, position + ENTRY_FLAGS);
            int nameLength = BitConverter.ToUInt16(directory, position + ENTRY_NAME_LENGTH);
            int restLength = BitConverter.ToUInt16(directory, position + ENTRY_EXTRA_LENGTH)
                + BitConverter.ToUInt16(directory, position + ENTRY_REMARK_LENGTH);
            FormatGuard.RequireRange(
                directory.Length, position + ENTRY_SIZE, nameLength + restLength, "A name in the zip's directory");

            Encoding encoding = (flags & UTF_8_FLAG) != 0 ? Encoding.UTF8 : GameText.ENCODING;
            var entry = new ZipEntry(
                encoding.GetString(directory, position + ENTRY_SIZE, nameLength),
                flags,
                BitConverter.ToUInt16(directory, position + ENTRY_METHOD),
                BitConverter.ToUInt32(directory, position + ENTRY_STORED_SIZE),
                BitConverter.ToUInt32(directory, position + ENTRY_CONTENT_SIZE),
                BitConverter.ToUInt32(directory, position + ENTRY_HEAD));
            position += ENTRY_SIZE + nameLength + restLength;
            return entry;
        }
    }
}
