using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// Numbers in what a map writes about its things. Whatever is missing or no number is as if nothing had been
    /// written.
    /// </summary>
    internal static class MapWords
    {
        private const int THIRD = 2;

        private static readonly char[] BLANKS = { ' ', '\t' };

        /// <param name="otherwise">What there is without the key.</param>
        public static float Number(this IReadOnlyDictionary<string, string> thing, string key, float otherwise) =>
            thing.TryGetValue(key, out string value) ? NumberOf(WordsOf(value), 0, otherwise) : otherwise;

        /// <summary>Three numbers behind each other.</summary>
        /// <param name="otherwise">What each of them is when it is missing.</param>
        /// <returns>False without the key.</returns>
        public static bool TryGetThree(
            this IReadOnlyDictionary<string, string> thing, string key, float otherwise, out Vector3 three)
        {
            bool isThere = thing.TryGetValue(key, out string value);
            string[] words = WordsOf(value);
            three = new Vector3(
                NumberOf(words, 0, otherwise), NumberOf(words, 1, otherwise), NumberOf(words, THIRD, otherwise));
            return isThere;
        }

        private static string[] WordsOf(string value) =>
            value?.Split(BLANKS, StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();

        private static float NumberOf(string[] words, int index, float otherwise) =>
            index < words.Length && TextNumbers.TryReadStart(words[index], out float number) ? number : otherwise;
    }
}
