using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Reading made-up archives.</summary>
    public sealed class ArchiveTests
    {
        private static readonly byte[] PACKED = Enumerable.Repeat((byte)7, 500).ToArray();
        private static readonly byte[] STORED = Encoding.ASCII.GetBytes("a stored entry");

        private string path;

        [SetUp]
        public void ChoosePath() =>
            path = Path.Combine(Path.GetTempPath(), "overdue-archive-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void DeleteFile() => File.Delete(path);

        [Test]
        public void ADatArchiveGivesPackedAndStoredEntries()
        {
            File.WriteAllBytes(path, MakeDat((@"walls\packed.tga", PACKED, true), ("walls/stored.tga", STORED, false)));

            Check(AdatArchive.Open(path));
        }

        [Test]
        public void AZipGivesItsEntriesAndNoFolders()
        {
            using (FileStream stream = File.Create(path))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                zip.CreateEntry("walls/");
                foreach ((string name, byte[] content) in new[] { ("walls/packed.tga", PACKED), ("walls/stored.tga", STORED) })
                {
                    using Stream entry = zip.CreateEntry(name).Open();
                    entry.Write(content, 0, content.Length);
                }
            }

            Check(ZipGameArchive.Open(path));
        }

        [Test]
        public void WhatIsNoArchiveIsRefused()
        {
            File.WriteAllBytes(path, new byte[64]);

            Assert.Throws<InvalidDataException>(() => AdatArchive.Open(path));
            Assert.Throws<InvalidDataException>(() => ZipGameArchive.Open(path));
        }

        private static void Check(IGameArchive archive)
        {
            Assert.That(archive.EntryNames, Is.EquivalentTo(new[] { "walls/packed.tga", "walls/stored.tga" }));
            Assert.That(archive.TryRead("WALLS/PACKED.TGA", out byte[] packed), Is.True);
            Assert.That(packed, Is.EqualTo(PACKED));
            Assert.That(archive.TryRead("walls/stored.tga", out byte[] stored), Is.True);
            Assert.That(stored, Is.EqualTo(STORED));
            Assert.That(archive.TryRead("walls/none.tga", out _), Is.False);
        }

        // The contents after a head of 16 bytes, then the directory with 144 bytes for each entry.
        private static byte[] MakeDat(params (string Name, byte[] Content, bool IsPacked)[] entries)
        {
            var contents = new MemoryStream();
            var directory = new MemoryStream();
            var writer = new BinaryWriter(directory);
            foreach ((string name, byte[] content, bool isPacked) in entries)
            {
                byte[] written = isPacked ? Pack(content) : content;
                writer.Write(Encoding.ASCII.GetBytes(name.PadRight(128, '\0')));
                writer.Write(16 + (int)contents.Length);
                writer.Write(content.Length);
                writer.Write(isPacked ? written.Length : 0);
                writer.Write(0);
                contents.Write(written, 0, written.Length);
            }

            return Encoding.ASCII.GetBytes("ADAT")
                .Concat(BitConverter.GetBytes(16 + (int)contents.Length))
                .Concat(BitConverter.GetBytes((int)directory.Length))
                .Concat(BitConverter.GetBytes(9))
                .Concat(contents.ToArray())
                .Concat(directory.ToArray())
                .ToArray();
        }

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
