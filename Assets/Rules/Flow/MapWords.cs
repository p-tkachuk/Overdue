using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Flow
{
    /// <summary>What the words of a line of the console say that leads into a map.</summary>
    internal sealed class MapWords
    {
        /// <summary>The command that such a line begins with.</summary>
        public const string COMMAND = "map";

        /// <summary>What a line can end with whose way is one between scenes.</summary>
        public const string BETWEEN_SCENES = "cinematic";

        // What the name of a start begins with. The data has other words in its place, which mean nothing.
        private const string START = "from";

        private static readonly char[] BLANKS = { ' ', '\t' };

        /// <param name="words">Those behind the command.</param>
        public MapWords(IReadOnlyList<string> words)
        {
            MapName = words.Count > 0 ? words[0] : string.Empty;
            Start = words.Count > 1 && words[1].StartsWith(START, StringComparison.OrdinalIgnoreCase) ? words[1] : null;
            IsBetweenScenes = words.Count > 1 && IsSame(words[^1], BETWEEN_SCENES);
        }

        /// <summary>Empty when the line names none.</summary>
        public string MapName { get; }

        /// <summary>Null for the usual one.</summary>
        public string Start { get; }

        public bool IsBetweenScenes { get; }

        /// <summary>Reads a whole line that was kept, and that no console takes apart.</summary>
        /// <returns>False when it has another command, or none.</returns>
        public static bool TryRead(string line, out MapWords words)
        {
            string[] all = line.Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);
            words = all.Length > 0 && IsSame(all[0], COMMAND) ? new MapWords(all.Skip(1).ToArray()) : null;
            return words != null;
        }

        private static bool IsSame(string one, string other) => one.Equals(other, StringComparison.OrdinalIgnoreCase);
    }
}
