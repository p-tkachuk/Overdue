using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>
    /// A word of a line about a control. Such a line is parted in its own way: a quote can begin within a word, as in
    /// message="Go on".
    /// </summary>
    internal readonly struct ControlWord
    {
        private const char QUOTE = '"';
        private const char BLANK = ' ';
        private const char EQUALS = '=';

        private ControlWord(string written)
        {
            int equals = written.IndexOf(EQUALS);
            Plain = Unquoted(written);
            Name = equals < 0 ? null : written.Substring(0, equals);
            Value = equals < 0 ? null : Unquoted(written.Substring(equals + 1));
        }

        /// <summary>The whole word without the quotes round it, for one that is no property.</summary>
        public string Plain { get; }

        /// <summary>The name of the property that it sets; null for none.</summary>
        public string Name { get; }

        /// <summary>What it sets it to, without the quotes round it.</summary>
        public string Value { get; }

        /// <summary>Parts a line at its spaces, but for those between two quotes or behind a last one.</summary>
        public static List<ControlWord> Part(string line)
        {
            var words = new List<ControlWord>();
            int start = 0;
            bool isQuoted = false;
            for (int at = 0; at <= line.Length; at++)
            {
                if (at == line.Length || (line[at] == BLANK && !isQuoted))
                {
                    if (at > start)
                    {
                        words.Add(new ControlWord(line.Substring(start, at - start)));
                    }

                    start = at + 1;
                }
                else if (line[at] == QUOTE)
                {
                    isQuoted = !isQuoted;
                }
            }

            return words;
        }

        private static string Unquoted(string text)
        {
            int start = text.Length > 0 && text[0] == QUOTE ? 1 : 0;
            int end = text.Length > start && text[text.Length - 1] == QUOTE ? text.Length - 1 : text.Length;
            return text.Substring(start, end - start);
        }
    }
}
