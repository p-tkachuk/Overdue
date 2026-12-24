using System;
using System.Text;

namespace Overdue.Parties
{
    /// <summary>Takes the remarks out of a text of the game's data.</summary>
    internal static class Remarks
    {
        private const string LINE = "//";
        private const string BEGIN = "/*";
        private const string END = "*/";

        private const char LINE_END = '\n';
        private const char BLANK = ' ';

        /// <returns>
        /// The text with a blank for each remark. A remark over several lines leaves their ends, so that what stands
        /// before it and behind it is not on one line.
        /// </returns>
        public static string Remove(string text)
        {
            var rest = new StringBuilder(text.Length);
            int at = 0;
            while (at < text.Length)
            {
                if (Stands(LINE, text, at))
                {
                    int end = text.IndexOf(LINE_END, at);
                    at = end < 0 ? text.Length : end;
                }
                else if (Stands(BEGIN, text, at))
                {
                    int end = text.IndexOf(END, at + BEGIN.Length, StringComparison.Ordinal);
                    end = end < 0 ? text.Length : end + END.Length;
                    rest.Append(BLANK);
                    for (; at < end; at++)
                    {
                        if (text[at] == LINE_END)
                        {
                            rest.Append(LINE_END);
                        }
                    }
                }
                else
                {
                    rest.Append(text[at]);
                    at++;
                }
            }

            return rest.ToString();
        }

        private static bool Stands(string mark, string text, int at) =>
            text[at] == mark[0] && at + 1 < text.Length && text[at + 1] == mark[1];
    }
}
