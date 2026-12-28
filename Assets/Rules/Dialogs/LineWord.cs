using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>A word of a line: the name of a command, or one of its arguments.</summary>
    internal readonly struct LineWord
    {
        private const char QUOTE = '"';

        public LineWord(string text, bool isQuoted, int start)
        {
            Text = text;
            IsQuoted = isQuoted;
            Start = start;
        }

        /// <summary>Without the quotes round it.</summary>
        public string Text { get; }

        /// <summary>Whether it had quotes: then it means itself, and is no name.</summary>
        public bool IsQuoted { get; }

        /// <summary>Whether it stands for the text of that name.</summary>
        public bool IsNameOfText => !IsQuoted && Names.IsOfText(Text);

        /// <summary>Where it begins in the line, with its quote.</summary>
        public int Start { get; }

        /// <summary>
        /// Parts a line at its blanks. What begins with a quote goes on to the next one, blanks and all.
        /// </summary>
        public static List<LineWord> Part(string line)
        {
            var words = new List<LineWord>();
            int at = SkipBlanks(line, 0);
            while (at < line.Length)
            {
                int start = at;
                bool isQuoted = line[at] == QUOTE;
                if (isQuoted)
                {
                    int end = line.IndexOf(QUOTE, at + 1);
                    end = end < 0 ? line.Length : end;
                    words.Add(new LineWord(line.Substring(at + 1, end - at - 1), true, start));
                    at = end + 1;
                }
                else
                {
                    while (at < line.Length && !IsBlank(line[at]))
                    {
                        at++;
                    }

                    words.Add(new LineWord(line.Substring(start, at - start), false, start));
                }

                at = SkipBlanks(line, at);
            }

            return words;
        }

        /// <summary>A text that is one word, whatever is in it.</summary>
        public static LineWord Of(string text)
        {
            int start = SkipBlanks(text, 0);
            return start < text.Length && text[start] == QUOTE
                ? Part(text)[0] : new LineWord(text.Trim(), false, start);
        }

        private static int SkipBlanks(string line, int at)
        {
            while (at < line.Length && IsBlank(line[at]))
            {
                at++;
            }

            return at;
        }

        private static bool IsBlank(char letter) => letter == ' ' || letter == '\t';
    }
}
