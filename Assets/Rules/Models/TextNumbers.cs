using System.Globalization;

namespace Overdue.Models
{
    /// <summary>Numbers that are written as text. A point is a point, whatever the computer's language is.</summary>
    internal static class TextNumbers
    {
        /// <summary>Reads a word that is a number and nothing else.</summary>
        public static bool TryRead(string word, out float number) =>
            TryReadStart(word, out number, out int length) && length == word.Length;

        /// <summary>Reads the number that a word begins with, such as 1 of "1,".</summary>
        public static bool TryReadStart(string word, out float number) => TryReadStart(word, out number, out _);

        private static bool TryReadStart(string word, out float number, out int length)
        {
            length = 0;
            if (length < word.Length && (word[length] == '-' || word[length] == '+'))
            {
                length++;
            }

            length = EndOfDigits(word, length);
            if (length < word.Length && word[length] == '.')
            {
                length = EndOfDigits(word, length + 1);
            }

            return float.TryParse(
                word.Substring(0, length), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out number) && !float.IsInfinity(number);
        }

        private static int EndOfDigits(string word, int at)
        {
            while (at < word.Length && word[at] >= '0' && word[at] <= '9')
            {
                at++;
            }

            return at;
        }
    }
}
