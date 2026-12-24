using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Files
{
    /// <summary>Paths as people typed them into the game's data, put in order.</summary>
    internal static class GamePath
    {
        public const char SEPARATOR = '/';

        private const string THE_SAME_FOLDER = ".";
        private const string THE_FOLDER_ABOVE = "..";

        /// <summary>The first character that is no control character.</summary>
        private const char FIRST_PRINTED = ' ';

        private static readonly char[] SEPARATORS = { SEPARATOR, '\\' };
        private static readonly char[] IMPOSSIBLE = { ':', '?', '*', '<', '>', '|', '"' };

        /// <summary>
        /// The path from the game's folder with single separators and without "." and "..". False when no file can be
        /// there: the path leads out of the game's folder, nothing is left of it, or it has an impossible character.
        /// </summary>
        public static bool TryOrder(string written, out string path)
        {
            path = null;
            if (written == null || written.IndexOfAny(IMPOSSIBLE) >= 0 || written.Any(letter => letter < FIRST_PRINTED))
            {
                return false;
            }

            var names = new List<string>();
            foreach (string name in written.Split(SEPARATORS, StringSplitOptions.RemoveEmptyEntries))
            {
                if (name == THE_FOLDER_ABOVE)
                {
                    if (names.Count == 0)
                    {
                        return false;
                    }

                    names.RemoveAt(names.Count - 1);
                }
                else if (name != THE_SAME_FOLDER)
                {
                    names.Add(name);
                }
            }

            path = string.Join(SEPARATOR.ToString(), names);
            return names.Count > 0;
        }
    }
}
