using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Levels
{
    /// <summary>
    /// Reads what a map writes about a thing. A key with nothing behind it is as good as none, and a number that is not
    /// there is 0.
    /// </summary>
    internal static class WordReading
    {
        /// <summary>What stands behind a key; null for nothing.</summary>
        public static string Read(this IReadOnlyDictionary<string, string> words, string key) =>
            words.TryGetValue(key, out string text) && !string.IsNullOrEmpty(text) ? text : null;

        public static bool Has(this IReadOnlyDictionary<string, string> words, string key) => words.Read(key) != null;

        /// <summary>Whether behind a key stands this, in any case.</summary>
        public static bool Has(this IReadOnlyDictionary<string, string> words, string key, string text) =>
            string.Equals(words.Read(key), text, StringComparison.OrdinalIgnoreCase);

        public static float ReadNumber(this IReadOnlyDictionary<string, string> words, string key) =>
            ToNumber(words.Read(key));

        /// <summary>A number without what it has behind the point.</summary>
        public static int ReadWhole(this IReadOnlyDictionary<string, string> words, string key) =>
            ToWhole(words.Read(key));

        /// <summary>Whether the thing has a flag.</summary>
        /// <param name="flag">The bit of it.</param>
        public static bool HasFlag(this IReadOnlyDictionary<string, string> words, int flag) =>
            (words.ReadWhole(MapKeys.FLAGS) & flag) != 0;

        /// <summary>Three numbers with blanks before and between them.</summary>
        public static Vector3 ReadVector(this IReadOnlyDictionary<string, string> words, string key)
        {
            string[] numbers = (words.Read(key) ?? string.Empty).Split(
                (char[])null, StringSplitOptions.RemoveEmptyEntries);
            return new Vector3(At(0), At(1), At(2));

            float At(int index) => index < numbers.Length ? ToNumber(numbers[index]) : 0;
        }

        /// <summary>How the thing is turned: maps write either all three angles or only the yaw.</summary>
        public static Vector3 ReadAngles(this IReadOnlyDictionary<string, string> words) => words.Has(MapKeys.ANGLES)
            ? words.ReadVector(MapKeys.ANGLES)
            : new Vector3(0, words.ReadNumber(MapKeys.YAW), 0);

        /// <summary>A number at the beginning of a text; 0 for one that no place could have.</summary>
        public static int ToWhole(string text)
        {
            double number = LeadingNumber.Of(text ?? string.Empty);
            return number >= int.MinValue && number <= int.MaxValue ? (int)number : 0;
        }

        // With hundreds of digits it would be more than any number, and whoever counts with that comes to nothing.
        private static float ToNumber(string text)
        {
            var number = (float)LeadingNumber.Of(text ?? string.Empty);
            return float.IsNaN(number) || float.IsInfinity(number) ? 0 : number;
        }
    }
}
