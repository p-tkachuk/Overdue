using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Overdue.Basics;

namespace Overdue.Flow
{
    /// <summary>
    /// The file of a list of scenes. It is packed, and in it is one scene behind the other: its number, its title and
    /// its script. Before each of the two texts stands its length.
    /// </summary>
    internal static class SeenListFile
    {
        /// <summary>The scenes up to the first that is not whole.</summary>
        /// <param name="isWhole">Whether these are all that is in the file.</param>
        /// <exception cref="InvalidDataException">It cannot be unpacked.</exception>
        /// <exception cref="IOException">The same, as Unity says it.</exception>
        public static IReadOnlyList<SeenScene> Read(byte[] file, out bool isWhole)
        {
            byte[] plain = Unpack(file);
            var scenes = new List<SeenScene>();
            int at = 0;
            int end = 0;
            while (TryReadNumber(plain, ref at, out int number) && TryReadText(plain, ref at, out string title)
                && TryReadText(plain, ref at, out string script))
            {
                scenes.Add(new SeenScene(number, title, script));
                end = at;
            }

            isWhole = end == plain.Length;
            return scenes;
        }

        public static byte[] Write(IEnumerable<SeenScene> scenes)
        {
            using var file = new MemoryStream();
            // What is packed is only whole when both are closed.
            using (var writer = new BinaryWriter(new GZipStream(file, CompressionLevel.Optimal)))
            {
                foreach (SeenScene scene in scenes)
                {
                    writer.Write(scene.Number);
                    WriteText(writer, scene.Title);
                    WriteText(writer, scene.Script);
                }
            }

            return file.ToArray();
        }

        private static byte[] Unpack(byte[] file)
        {
            using var packed = new GZipStream(new MemoryStream(file), CompressionMode.Decompress);
            using var plain = new MemoryStream();
            packed.CopyTo(plain);
            return plain.ToArray();
        }

        private static void WriteText(BinaryWriter writer, string text)
        {
            byte[] letters = GameText.ENCODING.GetBytes(text);
            writer.Write(letters.Length);
            writer.Write(letters);
        }

        private static bool TryReadText(byte[] plain, ref int at, out string text)
        {
            text = null;
            if (!TryReadNumber(plain, ref at, out int length) || length < 0 || length > plain.Length - at)
            {
                return false;
            }

            text = GameText.ENCODING.GetString(plain, at, length);
            at += length;
            return true;
        }

        private static bool TryReadNumber(byte[] plain, ref int at, out int number)
        {
            number = 0;
            if (plain.Length - at < sizeof(int))
            {
                return false;
            }

            number = BinaryPrimitives.ReadInt32LittleEndian(plain.AsSpan(at));
            at += sizeof(int);
            return true;
        }
    }
}
