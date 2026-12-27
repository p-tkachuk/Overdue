using System.Collections.Generic;

namespace Overdue.Skills
{
    /// <summary>Reads what a record says that it drops.</summary>
    internal static class DropText
    {
        private const char BETWEEN = ';';
        private const char OPENING = '[';
        private const char CLOSING = ']';

        /// <summary>
        /// Rows of parts, in the order of the text. Of each row only the first part counts that is there. What stands
        /// by itself is a row of its own, and brackets are one whose last part is there for certain.
        /// </summary>
        public static IEnumerable<IReadOnlyList<DropPart>> Rows(string text)
        {
            int from = 0;
            while (from < text.Length)
            {
                bool isBracket = text[from] == OPENING;
                if (isBracket)
                {
                    from++;
                }

                int end = isBracket ? text.IndexOf(CLOSING, from) : text.IndexOfAny(new[] { BETWEEN, OPENING }, from);
                if (end < 0)
                {
                    end = text.Length;
                }

                List<DropPart> row = Row(text.Substring(from, end - from), !isBracket);
                if (isBracket && row.Count > 0)
                {
                    row[row.Count - 1] = row[row.Count - 1].ForCertain();
                }

                yield return row;
                // An opening bracket is still to be read.
                from = end < text.Length && text[end] == OPENING ? end : end + 1;
            }
        }

        private static List<DropPart> Row(string text, bool isAlone)
        {
            var row = new List<DropPart>();
            foreach (string part in text.Split(BETWEEN))
            {
                if (!string.IsNullOrWhiteSpace(part))
                {
                    row.Add(DropPart.Read(part, isAlone));
                }
            }

            return row;
        }
    }
}
