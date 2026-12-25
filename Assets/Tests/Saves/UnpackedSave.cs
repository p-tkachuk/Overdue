using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>A file that was written, taken apart again.</summary>
    internal sealed class UnpackedSave
    {
        public const uint ENGINE = 0, GAME = 1, WALKS = 772845304, MUSIC = 1228461089;
        private const int FIELD = 256, FIELDS_AND_END = 1096 * FIELD + 24, WORD = 80;

        public UnpackedSave(byte[] file)
        {
            using var gzip = new GZipStream(new MemoryStream(file), CompressionMode.Decompress);
            using var all = new MemoryStream();
            gzip.CopyTo(all);
            Bytes = all.ToArray();
            int at = 20;
            Comment = TextAt(ref at);
            User = TextAt(ref at);
            Played = BitConverter.ToInt32(Bytes, at);
            at += 4;
            Last = TextAt(ref at);
            while (at < Bytes.Length)
            {
                int length = BitConverter.ToInt32(Bytes, at + 8);
                Blocks.Add((BitConverter.ToUInt32(Bytes, at), BitConverter.ToUInt32(Bytes, at + 4),
                    Bytes.Skip(at + 12).Take(length).ToArray()));
                at += 12 + length;
            }
        }

        public byte[] Bytes { get; }

        public string Comment { get; }

        public string User { get; }

        public int Played { get; }

        public string Last { get; }

        public List<(uint Module, uint Kind, byte[] Bytes)> Blocks { get; } = new List<(uint, uint, byte[])>();

        /// <summary>The numbers of the entities in the order of the file.</summary>
        public IEnumerable<int> Entities => Blocks.Where(IsEntity).Select(one => BitConverter.ToInt32(one.Bytes, 0));

        /// <summary>The only block of a kind; null for none.</summary>
        public SavedNumbers Find(uint module, uint kind) => Blocks.Where(one => one.Module == module && one.Kind == kind)
            .Select(one => new SavedNumbers(one.Bytes)).SingleOrDefault();

        public SavedNumbers Entity(int number) =>
            new SavedNumbers(Blocks.Single(one => IsEntity(one) && BitConverter.ToInt32(one.Bytes, 0) == number).Bytes);

        /// <summary>The block about how an entity walks; null when none stands behind it.</summary>
        public SavedNumbers Walk(int number)
        {
            int index = Blocks.FindIndex(one => IsEntity(one) && BitConverter.ToInt32(one.Bytes, 0) == number) + 1;
            return index < Blocks.Count && Blocks[index].Module == WALKS && Blocks[index].Kind == 1
                ? new SavedNumbers(Blocks[index].Bytes) : null;
        }

        /// <summary>One of the many fields of the first block.</summary>
        public string Field(int number)
        {
            byte[] block = Find(ENGINE, 0).Bytes;
            return SavedNumbers.TextIn(block, block.Length - FIELDS_AND_END + number * FIELD, FIELD);
        }

        private static bool IsEntity((uint Module, uint Kind, byte[] Bytes) one) => one.Module == GAME && one.Kind == 1;

        private string TextAt(ref int at)
        {
            int length = BitConverter.ToInt32(Bytes, at);
            at += 4 + length;
            return Encoding.GetEncoding("ISO-8859-1").GetString(Bytes, at - length, length);
        }

        /// <summary>What stands where in a block.</summary>
        internal sealed class SavedNumbers
        {
            public SavedNumbers(byte[] bytes) => Bytes = bytes;

            public byte[] Bytes { get; }

            public int Whole(int at) => BitConverter.ToInt32(Bytes, at);

            public float Float(int at) => BitConverter.ToSingle(Bytes, at);

            public int Byte(int at) => Bytes[at];

            public short Short(int at) => BitConverter.ToInt16(Bytes, at);

            public Vector3 Three(int at) => new Vector3(Float(at), Float(at + 4), Float(at + 8));

            public string Text(int at) => TextIn(Bytes, at, WORD);

            /// <summary>The places of the numbers of four bytes that are not as in another block.</summary>
            public IEnumerable<int> Changed(byte[] before) => Enumerable.Range(0, Bytes.Length / 4).Select(index => index * 4)
                .Where(at => BitConverter.ToInt32(Bytes, at) != BitConverter.ToInt32(before, at));

            public static string TextIn(byte[] bytes, int at, int most) =>
                Encoding.GetEncoding("ISO-8859-1").GetString(bytes, at, most).Split('\0')[0];
        }
    }
}
