using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Tests
{
    /// <summary>The blocks of a story as they stand in a file, made of what is in them.</summary>
    internal static class StoryBlocks
    {
        public const uint GAME = 1, DIALOGS = 1253;
        public const int WINDOWS = 40, LONG_ARRAYS = 40000, SHORT_ARRAYS = 5632;

        /// <summary>Those of the dialogs that every save has, when nothing has happened yet.</summary>
        public static (uint Module, uint Kind, byte[] Bytes)[] OfNothing() => new[]
        {
            Numbers(), LongArrays(), ShortArrays(), Scenes(), Windows(), Opened(), Entered(0),
        };

        /// <summary>One about what is gone.</summary>
        public static (uint, uint, byte[]) Gone(string row) => (GAME, 7, Latin(row + "\0"));

        /// <summary>
        /// Two classes and an entry for each pair: one block that counts them, and one with three rows of ten names. The second
        /// is there only when there are some.
        /// </summary>
        public static (uint, uint, byte[])[] Pairs(params (string First, string Second, string Entry)[] pairs)
        {
            var count = (GAME, 8u, BitConverter.GetBytes(pairs.Length));
            string Row(Func<(string First, string Second, string Entry), string> one) =>
                string.Concat(pairs.Select(pair => one(pair).PadRight(40, '\0'))).PadRight(400, '\0');
            return pairs.Length == 0 ? new[] { count }
                : new[] { count, (GAME, 9u, Latin(Row(one => one.First) + Row(one => one.Second) + Row(one => one.Entry))) };
        }

        /// <summary>The numbers, in the order that is given.</summary>
        public static (uint, uint, byte[]) Numbers(params (string Name, float Number)[] rows) =>
            (DIALOGS, 1, rows.SelectMany(one => Name(one.Name).Concat(BitConverter.GetBytes(one.Number))).ToArray());

        public static (uint, uint, byte[]) Text(string name, string text) =>
            (DIALOGS, 3, Name(name).Concat(Counted(text)).ToArray());

        public static (uint, uint, byte[]) File(string name) => (DIALOGS, 13, Counted(name));

        /// <summary>The arrays A to D, all 0 but for some, each by its place among all four.</summary>
        public static (uint, uint, byte[]) LongArrays(params (int Place, float Number)[] numbers) =>
            (DIALOGS, 9, Row(LONG_ARRAYS, numbers));

        /// <summary>The arrays E to Z.</summary>
        public static (uint, uint, byte[]) ShortArrays(params (int Place, float Number)[] numbers) =>
            (DIALOGS, 10, Row(SHORT_ARRAYS, numbers));

        /// <summary>The numbers of the open windows, by their places.</summary>
        public static (uint, uint, byte[]) Windows(params (int Place, int Number)[] windows) => (DIALOGS, 7, Row(WINDOWS, windows));

        /// <summary>When they opened.</summary>
        public static (uint, uint, byte[]) Opened(params (int Place, int Time)[] times) => (DIALOGS, 12, Row(WINDOWS, times));

        public static (uint, uint, byte[]) Entered(int time) => (DIALOGS, 11, BitConverter.GetBytes(time));

        /// <summary>The scenes beside the game.</summary>
        public static (uint, uint, byte[]) Scenes(params string[] names) =>
            (DIALOGS, 5, Latin(string.Concat(names.Select(name => name + "\0"))));

        /// <summary>A name in its 40 bytes.</summary>
        public static byte[] Name(string name) => Latin(name.PadRight(40, '\0'));

        private static byte[] Counted(string text) => BitConverter.GetBytes(text.Length + 1).Concat(Latin(text + "\0")).ToArray();

        private static byte[] Latin(string text) => text.Select(letter => (byte)letter).ToArray();

        private static byte[] Row(int count, IEnumerable<(int Place, float Number)> numbers)
        {
            var row = new float[count];
            foreach ((int place, float number) in numbers)
            {
                row[place] = number;
            }

            return row.SelectMany(BitConverter.GetBytes).ToArray();
        }

        private static byte[] Row(int count, IEnumerable<(int Place, int Number)> numbers)
        {
            var row = new int[count];
            foreach ((int place, int number) in numbers)
            {
                row[place] = number;
            }

            return row.SelectMany(BitConverter.GetBytes).ToArray();
        }
    }
}
