using System;
using System.Collections.Generic;

namespace Overdue.Scenes
{
    /// <summary>Which script follows which, by their names in any case.</summary>
    internal sealed class Chains
    {
        private static readonly char[] ENDS = { ' ', ',', '\t' };

        private readonly Dictionary<string, string> next =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Has each script in a text follow the one before it.</summary>
        /// <param name="text">Names with blanks, commas or other signs between them, such as "one &amp; two".</param>
        public void Add(string text)
        {
            string before = null;
            foreach (string name in NamesIn(text))
            {
                if (before != null)
                {
                    next[before] = name;
                }

                before = name;
            }
        }

        public bool TryFind(string name, out string follower) => next.TryGetValue(name, out follower);

        private static IEnumerable<string> NamesIn(string text)
        {
            int at = 0;
            while (at < text.Length)
            {
                if (!IsLetter(text[at]))
                {
                    at++;
                    continue;
                }

                int end = text.IndexOfAny(ENDS, at);
                end = end < 0 ? text.Length : end;
                yield return text.Substring(at, end - at);
                at = end;
            }
        }

        private static bool IsLetter(char sign) => (sign >= 'a' && sign <= 'z') || (sign >= 'A' && sign <= 'Z');
    }
}
