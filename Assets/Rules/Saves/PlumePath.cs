using System;
using System.Text;

namespace Overdue.Saves
{
    /// <summary>
    /// The path of the script of a plume, which stands in a save, and its name, by which the program and the maps call
    /// it.
    /// </summary>
    internal static class PlumePath
    {
        private const string FOLDER = "particles/";
        private const string ENDING = ".apd";
        private const char SEPARATOR = '/';
        private const char SEPARATOR_OF_MAPS = '\\';

        /// <summary>The whole path, the same for all ways to write one name.</summary>
        public static string Of(string script)
        {
            var path = new StringBuilder(FOLDER);
            bool isBehindSeparator = false;
            foreach (char letter in script.ToLowerInvariant())
            {
                bool isSeparator = letter == SEPARATOR || letter == SEPARATOR_OF_MAPS;
                if (!isSeparator)
                {
                    path.Append(letter);
                }
                else if (!isBehindSeparator)
                {
                    path.Append(SEPARATOR);
                }

                isBehindSeparator = isSeparator;
            }

            string whole = path.ToString();
            return whole.EndsWith(ENDING, StringComparison.Ordinal) ? whole : whole + ENDING;
        }

        /// <summary>The name in a path. Where the folder or the ending is missing, the rest is the name.</summary>
        public static string NameIn(string path)
        {
            int from = path.StartsWith(FOLDER, StringComparison.OrdinalIgnoreCase) ? FOLDER.Length : 0;
            string name = path.Substring(from);
            return name.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase)
                ? name.Substring(0, name.Length - ENDING.Length) : name;
        }
    }
}
