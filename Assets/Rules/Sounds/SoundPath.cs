using System;
using System.Collections.Generic;

namespace Overdue.Sounds
{
    /// <summary>Which files a name can mean that the game's data writes for a sound.</summary>
    internal static class SoundPath
    {
        private const string WAVE = ".wav";
        private const string PACKED = ".mp3";
        private const string OUT = "..";
        private const string HERE = ".";
        private const char DRIVE = ':';

        // The first that has the file counts.
        private static readonly string[] FOLDERS = { "sound/", "music/", string.Empty };

        /// <summary>Whether this is the name or the path of a file that stays packed.</summary>
        public static bool IsPacked(string name) => name.EndsWith(PACKED, StringComparison.OrdinalIgnoreCase);

        /// <summary>The paths to look at, in small letters, and in the order in which they count.</summary>
        public static IEnumerable<string> Of(string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOf(DRIVE) >= 0)
            {
                yield break;
            }

            string whole = Has(name, WAVE) || Has(name, PACKED) ? name : name + WAVE;
            foreach (string folder in FOLDERS)
            {
                string path = Straighten(folder + whole.ToLowerInvariant());
                if (path.Length > 0)
                {
                    yield return path;
                }
            }
        }

        // Without doubled slashes and ways back out of a folder; empty for a path that leaves the game's files.
        private static string Straighten(string path)
        {
            var parts = new List<string>();
            foreach (string part in path.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part == OUT)
                {
                    if (parts.Count == 0)
                    {
                        return string.Empty;
                    }

                    parts.RemoveAt(parts.Count - 1);
                }
                else if (part != HERE)
                {
                    parts.Add(part);
                }
            }

            return string.Join("/", parts);
        }

        private static bool Has(string name, string ending) =>
            name.IndexOf(ending, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
