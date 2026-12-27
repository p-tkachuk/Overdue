using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>Reads what the keys and values of one block of a layout mean.</summary>
    internal sealed class LayoutBlockReader
    {
        private const string CLASS_KEY = "classname";
        private const string NUMBER_KEY = "uid";
        private const string PLACE_KEY = "origin";
        private const string ANGLES_KEY = "angles";
        private const string WAYS_KEY = "alisttext";

        private const string SPOT_CLASS = "info_battle_posp";
        private const string ARENA_CLASS = "info_battle_manager";

        private const char SEVERAL_RECORDS = '*';
        private const char RECORD_END = ';';
        private const char TIMES_START = ',';

        /// <summary>Far more than any file has. Keeps a slip of the pen from filling the memory.</summary>
        private const int MOST_TIMES = 10000;

        private const char WAY_START = '|';
        private const char WAY_WORD_START = '*';
        private const string WALKING = "no";

        private const int AXES = 3;

        private readonly IReadOnlyDictionary<string, string> words;
        private readonly int line;

        /// <param name="words">Found without case.</param>
        /// <param name="line">Where the block begins, to name it by when it is broken.</param>
        public LayoutBlockReader(IReadOnlyDictionary<string, string> words, int line)
        {
            this.words = words;
            this.line = line;
        }

        /// <exception cref="InvalidDataException">The block is broken.</exception>
        public Block Read()
        {
            if (!words.TryGetValue(CLASS_KEY, out string className) || className.Length == 0)
            {
                throw new InvalidDataException($"line {line}: the block that begins here has no {CLASS_KEY}.");
            }

            BlockKind kind = KindOf(className);
            return new Block(
                kind, ReadNumber(), ReadVector(PLACE_KEY), ReadVector(ANGLES_KEY),
                kind == BlockKind.Fighter ? ReadRecords(className) : Array.Empty<string>(),
                kind == BlockKind.Spot ? ReadWays() : Array.Empty<Way>(), words);
        }

        private static BlockKind KindOf(string className) =>
            IsSame(className, SPOT_CLASS) ? BlockKind.Spot
            : IsSame(className, ARENA_CLASS) ? BlockKind.Arena
            : BlockKind.Fighter;

        private int ReadNumber()
        {
            if (!words.TryGetValue(NUMBER_KEY, out string value))
            {
                return 0;
            }

            return IsWhole(value, out int number) ? number : throw Broken(NUMBER_KEY);
        }

        private Vector3 ReadVector(string key)
        {
            if (!words.TryGetValue(key, out string value))
            {
                return Vector3.Zero;
            }

            string[] parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != AXES || !IsNumber(parts[0], out float x) || !IsNumber(parts[1], out float y)
                || !IsNumber(parts[2], out float z))
            {
                throw Broken(key);
            }

            return new Vector3(x, y, z);
        }

        /// <summary>"Tall Rat" is one record; "*Tall Rat,3;Rat,1" are two, the first of them three times.</summary>
        private IReadOnlyList<string> ReadRecords(string className)
        {
            if (className[0] != SEVERAL_RECORDS)
            {
                return new[] { className };
            }

            var records = new List<string>();
            foreach (string part in className.Substring(1).Split(RECORD_END))
            {
                int comma = part.LastIndexOf(TIMES_START);
                if (comma < 0 || !IsWhole(part.Substring(comma + 1), out int times) || times < 0 || times > MOST_TIMES)
                {
                    throw Broken(CLASS_KEY);
                }

                records.AddRange(Enumerable.Repeat(part.Substring(0, comma).Trim(' '), times));
            }

            return records;
        }

        /// <summary>"|13*no|14*20000:7" are two ways: one walks to 13, and an entry brings one to 14.</summary>
        private IReadOnlyList<Way> ReadWays()
        {
            var ways = new List<Way>();
            if (!words.TryGetValue(WAYS_KEY, out string value))
            {
                return ways;
            }

            foreach (string part in value.Split(WAY_START, StringSplitOptions.RemoveEmptyEntries))
            {
                int star = part.IndexOf(WAY_WORD_START);
                if (star < 0 || !IsWhole(part.Substring(0, star), out int to))
                {
                    throw Broken(WAYS_KEY);
                }

                string word = part.Substring(star + 1).Trim(' ');
                ways.Add(new Way(to, IsSame(word, WALKING) ? null : word));
            }

            return ways;
        }

        private InvalidDataException Broken(string key) => new InvalidDataException(
            $"line {line}: the block that begins here has a wrong value for {key}: \"{words[key]}\".");

        private static bool IsSame(string word, string other) =>
            string.Equals(word, other, StringComparison.OrdinalIgnoreCase);

        private static bool IsWhole(string text, out int number) =>
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);

        private static bool IsNumber(string text, out float number) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
    }
}
