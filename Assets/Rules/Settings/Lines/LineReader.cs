using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>Divides a text into lines and these into words.</summary>
    internal static class LineReader
    {
        private const char END_OF_TEXT_LINE = '\n';
        private const char END_OF_LINE = ';';
        private const char MARK = '"';
        private const string REMARK = "//";

        // This and all characters before it are between words.
        private const char LAST_BLANK = ' ';

        /// <summary>Reads the line that begins at a place in a text.</summary>
        /// <param name="words">Gets its words, which may be none. Empty before.</param>
        /// <param name="rest">Where in the text all words but the first one stand, with their marks.</param>
        /// <returns>Where the next line begins: at the end of the text when there is none.</returns>
        public static int Read(string text, int at, List<string> words, out Range rest)
        {
            rest = default;
            while (at < text.Length)
            {
                char next = text[at];
                if (next == END_OF_TEXT_LINE || next == END_OF_LINE)
                {
                    return at + 1;
                }

                if (next <= LAST_BLANK)
                {
                    at++;
                    continue;
                }

                if (string.CompareOrdinal(text, at, REMARK, 0, REMARK.Length) == 0)
                {
                    int end = text.IndexOf(END_OF_TEXT_LINE, at);
                    return end < 0 ? text.Length : end + 1;
                }

                int start = at;
                at = next == MARK ? ReadMarked(text, at + 1, words) : ReadWord(text, at, words);
                if (words.Count > 1)
                {
                    rest = words.Count == 2 ? start..at : rest.Start..at;
                }
            }

            return at;
        }

        // A mark that is missing is taken to be at the end of the line of text.
        private static int ReadMarked(string text, int start, List<string> words)
        {
            int end = start;
            while (end < text.Length && text[end] != MARK && text[end] != END_OF_TEXT_LINE)
            {
                end++;
            }

            words.Add(text.Substring(start, end - start));
            return end < text.Length && text[end] == MARK ? end + 1 : end;
        }

        private static int ReadWord(string text, int start, List<string> words)
        {
            int end = start;
            while (end < text.Length && text[end] > LAST_BLANK && text[end] != END_OF_LINE && text[end] != MARK)
            {
                end++;
            }

            words.Add(text.Substring(start, end - start));
            return end;
        }
    }
}
