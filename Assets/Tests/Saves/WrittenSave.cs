using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// A save written from nothing, with the world, the leader and whatever a test puts into it. All in it can be
    /// written wrongly too.
    /// </summary>
    internal sealed class WrittenSave
    {
        public const uint ENGINE = 0, GAME = 1, WALKS = 772845304, MUSIC = 1228461089;
        private const int LAMPS = 1031, SOUNDS = 519, FIELDS = 1096, FIELD = 256;

        private readonly SavedMap map;
        private readonly Dictionary<int, string> lamps = new Dictionary<int, string> { [0] = "m", [63] = "a" };
        private readonly Dictionary<int, string> sounds = new Dictionary<int, string>();
        private readonly List<(int Number, bool IsUsed)> corners = new List<(int, bool)>();

        public WrittenSave(SavedMap map)
        {
            this.map = map;
            Checksum = ChecksumOf(map.ThingsText);
            Entities.Add(new WrittenEntity(0, "worldspawn").Whole(272, 3).Model(".0002 .1 .1 .1"));
            Entities.Add(new WrittenEntity(1, "member").Whole(272, 2).Whole(1708, 1));
        }

        public int[] Marks { get; } = { 1004, 988, 432, 38543406 };

        public string Comment { get; set; } = "At the harbour\nafter noon";

        public int Played { get; set; } = 90500;

        public string MapName { get; set; } = "harbour";

        public int Ticks { get; set; } = 500;

        public int Checksum { get; set; }

        public string Music { get; set; } = "mp3/harbour/waves.mp3";

        public List<WrittenEntity> Entities { get; } = new List<WrittenEntity>();

        public WrittenEntity World => Entities[0];

        public WrittenEntity Leader => Entities[1];

        /// <summary>
        /// Further blocks: some stand before all but the first, some before those of the entities, the others behind all.
        /// </summary>
        public List<(uint Module, uint Kind, byte[] Bytes)> Before { get; } = new List<(uint, uint, byte[])>();

        public List<(uint Module, uint Kind, byte[] Bytes)> Between { get; } = new List<(uint, uint, byte[])>();

        /// <summary>Those that stand right behind the time of the level.</summary>
        public List<(uint Module, uint Kind, byte[] Bytes)> Pairs { get; } = new List<(uint, uint, byte[])>();

        public List<(uint Module, uint Kind, byte[] Bytes)> Behind { get; } = new List<(uint, uint, byte[])>();

        public WrittenSave With(params WrittenEntity[] entities)
        {
            Entities.AddRange(entities);
            return this;
        }

        /// <summary>How a lamp shines: "a" is not at all.</summary>
        public WrittenSave WithLamp(int number, string shines)
        {
            lamps[number] = shines;
            return this;
        }

        /// <summary>The name of a sound that the level knows, by its number.</summary>
        public WrittenSave WithSound(int number, string name)
        {
            sounds[number] = name;
            return this;
        }

        /// <summary>The table of the corners that somebody can walk to, by the numbers of their entities.</summary>
        public WrittenSave WithCorners(params int[] numbers)
        {
            corners.AddRange(numbers.Select(number => (number, true)));
            return this;
        }

        public WrittenSave WithUnusedCorner(int number)
        {
            corners.Add((number, false));
            return this;
        }

        /// <summary>All blocks as they stand in the file, each with its head.</summary>
        public IEnumerable<byte[]> Blocks()
        {
            yield return Block(ENGINE, 0, OfEngine());
            foreach ((uint module, uint kind, byte[] bytes) in Before)
            {
                yield return Block(module, kind, bytes);
            }

            yield return Block(GAME, 6, BitConverter.GetBytes(Checksum));
            foreach ((uint module, uint kind, byte[] bytes) in Between)
            {
                yield return Block(module, kind, bytes);
            }

            foreach (WrittenEntity entity in Entities)
            {
                yield return Block(GAME, 1, entity.Bytes);
                if (entity.Walk != null)
                {
                    yield return Block(WALKS, 1, entity.Walk);
                }
            }

            var level = new byte[524];
            BitConverter.GetBytes(Ticks).CopyTo(level, 0);
            BitConverter.GetBytes((float)(Ticks * 0.1)).CopyTo(level, 4);
            yield return Block(GAME, 3, level);
            foreach ((uint module, uint kind, byte[] bytes) in Pairs)
            {
                yield return Block(module, kind, bytes);
            }

            if (Music != null)
            {
                yield return Block(MUSIC, 0, Text(Music));
            }

            yield return Block(WALKS, 0, OfCorners());
            foreach ((uint module, uint kind, byte[] bytes) in Behind)
            {
                yield return Block(module, kind, bytes);
            }
        }

        public byte[] Header() => Marks.SelectMany(BitConverter.GetBytes)
            .Concat(BitConverter.GetBytes(24 + Comment.Length + "UserName".Length)).Concat(Text(Comment))
            .Concat(Text("UserName")).Concat(BitConverter.GetBytes(Played)).Concat(Text(string.Empty)).ToArray();

        public byte[] Unpacked() => Joined(Blocks().Prepend(Header()));

        public byte[] File() => Pack(Unpacked());

        public static byte[] Pack(byte[] plain)
        {
            using var packed = new MemoryStream();
            using (var gzip = new GZipStream(packed, CompressionLevel.Fastest, true))
            {
                gzip.Write(plain, 0, plain.Length);
            }

            return packed.ToArray();
        }

        public static byte[] Block(uint module, uint kind, byte[] bytes) => Joined(new[]
        {
            BitConverter.GetBytes(module), BitConverter.GetBytes(kind), BitConverter.GetBytes(bytes.Length), bytes,
        });

        public static byte[] Joined(IEnumerable<byte[]> pieces)
        {
            using var whole = new MemoryStream();
            foreach (byte[] piece in pieces)
            {
                whole.Write(piece, 0, piece.Length);
            }

            return whole.ToArray();
        }

        public static byte[] Text(string text) =>
            BitConverter.GetBytes(text.Length).Concat(text.Select(letter => (byte)letter)).ToArray();

        public static int ChecksumOf(string text)
        {
            int sum = 0;
            foreach (char letter in text.Take(text.Length - 1))
            {
                sum = unchecked((sum + (letter < 128 ? letter : letter - 256)) * 31);
            }

            return sum;
        }

        private byte[] OfEngine()
        {
            byte[] names = Text(MapName).Concat(Text(MapName)).ToArray();
            var bytes = new byte[names.Length + 1372 + FIELDS * FIELD + 24];
            names.CopyTo(bytes, 0);
            foreach (KeyValuePair<int, string> lamp in lamps)
            {
                Encoding.ASCII.GetBytes(lamp.Value + "\0?")
                    .CopyTo(bytes, names.Length + 1372 + (LAMPS + lamp.Key) * FIELD);
            }

            foreach (KeyValuePair<int, string> sound in sounds)
            {
                Encoding.ASCII.GetBytes(sound.Value).CopyTo(bytes, names.Length + 1372 + (SOUNDS + sound.Key) * FIELD);
            }

            return bytes;
        }

        private byte[] OfCorners()
        {
            var bytes = new byte[8 + corners.Count * 44];
            BitConverter.GetBytes(corners.Count).CopyTo(bytes, 0);
            BitConverter.GetBytes(8).CopyTo(bytes, 4);
            for (int index = 0; index < corners.Count; index++)
            {
                BitConverter.GetBytes(corners[index].IsUsed ? 1 : 0).CopyTo(bytes, 8 + index * 44);
                BitConverter.GetBytes(corners[index].Number).CopyTo(bytes, 8 + index * 44 + 4);
            }

            return bytes;
        }
    }
}
