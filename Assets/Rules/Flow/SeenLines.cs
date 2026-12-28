using System;
using System.Collections.Generic;
using System.Text;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// The text that says who is seen in a photograph: a line for each, with the class name, the target name and the
    /// sequence.
    /// </summary>
    internal static class SeenLines
    {
        // Stands for a word that somebody does not have.
        private const string NO_WORD = "(null)";

        // How wide a word is at least. It stands at the right of that.
        private const int WIDTH = 20;

        private const char BLANK = ' ';
        private const char LINE_FEED = '\n';
        private const int WORDS_OF_ONE = 3;

        // Not all that .NET takes for a blank: two letters of Latin-1 would be among them.
        private static readonly char[] BLANKS = { BLANK, '\t', LINE_FEED, '\v', '\f', '\r' };

        public static byte[] Write(IReadOnlyList<Photographed> seen)
        {
            var text = new StringBuilder();
            foreach (Photographed one in seen)
            {
                AddWord(text, one.ClassName);
                AddWord(text, one.TargetName);
                AddWord(text, one.Sequence);
                text.Append(LINE_FEED);
            }

            return GameText.ENCODING.GetBytes(text.ToString());
        }

        /// <summary>
        /// Reads it word by word, wherever its lines end. Fewer than three words at the end do not count.
        /// </summary>
        public static IReadOnlyList<Photographed> Read(byte[] file)
        {
            string[] words = GameText.ENCODING.GetString(file).Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);
            var seen = new Photographed[words.Length / WORDS_OF_ONE];
            for (int one = 0; one < seen.Length; one++)
            {
                int first = one * WORDS_OF_ONE;
                seen[one] = new Photographed(
                    WordOrNull(words[first]), WordOrNull(words[first + 1]), WordOrNull(words[first + 2]));
            }

            return seen;
        }

        private static void AddWord(StringBuilder text, string word) =>
            text.Append((word ?? NO_WORD).PadLeft(WIDTH)).Append(BLANK);

        private static string WordOrNull(string word) => word == NO_WORD ? null : word;
    }
}
