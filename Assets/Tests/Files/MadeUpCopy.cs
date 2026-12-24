using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up installed copy of the game in the temp folder: files on the disk, patches and archives. It is deleted
    /// at the end.
    /// </summary>
    internal sealed class MadeUpCopy : IDisposable
    {
        private const int HEAD = 16;
        private const int NAME = 128;
        private const int VERSION = 9;

        private readonly string install =
            Path.Combine(Path.GetTempPath(), "overdue-files-" + Guid.NewGuid().ToString("N"));

        public MadeUpCopy()
        {
            Data = Path.Combine(install, "data");
            Directory.CreateDirectory(Data);
        }

        /// <summary>The folder with the data, which is right in the install's.</summary>
        public string Data { get; }

        public static byte[] Bytes(string text) => Encoding.GetEncoding(28591).GetBytes(text);

        /// <summary>Writes a file on the disk.</summary>
        /// <param name="path">From the folder with the data; may begin with "..".</param>
        public void Write(string path, byte[] content)
        {
            string place = Path.GetFullPath(Path.Combine(Data, path));
            Directory.CreateDirectory(Path.GetDirectoryName(place));
            File.WriteAllBytes(place, content);
        }

        public void Write(string path, string content) => Write(path, Bytes(content));

        /// <summary>Writes a patch, with the content of each entry.</summary>
        public void WriteZip(int number, params (string Name, string Content)[] entries)
        {
            using FileStream stream = File.Create(Path.Combine(Data, $"anox{number}.zip"));
            using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
            foreach ((string name, string content) in entries)
            {
                using Stream entry = zip.CreateEntry(name).Open();
                entry.Write(Bytes(content), 0, content.Length);
            }
        }

        /// <summary>
        /// Writes an archive: the contents after a head, then the directory. Every second entry is packed.
        /// </summary>
        public void WriteDat(string name, params (string Name, string Content)[] entries)
        {
            var contents = new MemoryStream();
            var directory = new MemoryStream();
            var writer = new BinaryWriter(directory);
            for (int index = 0; index < entries.Length; index++)
            {
                bool isPacked = index % 2 == 1;
                byte[] content = Bytes(entries[index].Content);
                byte[] written = isPacked ? Pack(content) : content;
                writer.Write(Bytes(entries[index].Name.PadRight(NAME, '\0')));
                writer.Write(HEAD + (int)contents.Length);
                writer.Write(content.Length);
                writer.Write(isPacked ? written.Length : 0);
                writer.Write(0);
                contents.Write(written, 0, written.Length);
            }

            IEnumerable<byte> file = Bytes("ADAT")
                .Concat(BitConverter.GetBytes(HEAD + (int)contents.Length))
                .Concat(BitConverter.GetBytes((int)directory.Length))
                .Concat(BitConverter.GetBytes(VERSION))
                .Concat(contents.ToArray())
                .Concat(directory.ToArray());
            Write(name + ".dat", file.ToArray());
        }

        public void Dispose() => Directory.Delete(install, true);

        // Zlib: a head of two bytes, then the packed bytes.
        private static byte[] Pack(byte[] content)
        {
            var packed = new MemoryStream();
            packed.Write(new byte[] { 0x78, 0x9C }, 0, 2);
            using (var deflate = new DeflateStream(packed, CompressionMode.Compress, true))
            {
                deflate.Write(content, 0, content.Length);
            }

            return packed.ToArray();
        }
    }
}
