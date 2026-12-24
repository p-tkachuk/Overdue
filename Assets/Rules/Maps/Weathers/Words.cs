using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Overdue.Maps
{
    /// <summary>Reads the words and numbers that maps and lines of the console write.</summary>
    internal static class Words
    {
        private static readonly char[] BLANKS = { ' ', '\t', '\r', '\n' };

        // Only what a word begins with counts.
        private static readonly Regex NUMBER = new Regex(
            @"^[+-]?([0-9]+(\.[0-9]*)?|\.[0-9]+)([eE][+-]?[0-9]+)?", RegexOptions.Compiled);

        /// <summary>The words of a text, which are divided by blanks.</summary>
        public static string[] Divide(string text) => text.Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>The number that a word is or begins with; 0 for any other word.</summary>
        public static float ToNumber(string word)
        {
            // One that is too large for a number is no more useful than none.
            return double.TryParse(
                    NUMBER.Match(word).Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                && float.IsFinite((float)number)
                ? (float)number : 0;
        }
    }
}
