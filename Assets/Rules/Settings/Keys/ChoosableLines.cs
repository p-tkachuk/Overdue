using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Settings
{
    /// <summary>The lines whose keys the player chooses. Some have one more key that is always theirs.</summary>
    internal static class ChoosableLines
    {
        private static readonly (string Line, string FixedKey)[] TABLE =
        {
            ("+forward", "UPARROW"),
            ("+moveleft", "LEFTARROW"),
            ("+moveright", "RIGHTARROW"),
            ("+back", "DOWNARROW"),
            ("+wskill", null),
            ("invoke 1000:8", null),
            ("invoke 980:1", "TAB"),
            ("selectforward", null),
        };

        /// <summary>All of them, in their order in a user's file.</summary>
        public static readonly IReadOnlyList<string> ALL = Array.AsReadOnly(TABLE.Select(row => row.Line).ToArray());

        /// <summary>Finds one as the table writes it. The case does not count.</summary>
        /// <returns>Whether it is one of them.</returns>
        public static bool TryFind(string line, out string found)
        {
            found = ALL.FirstOrDefault(choosable => KeyLines.AreSame(choosable, line));
            return found != null;
        }

        /// <summary>Finds the key that is always a line's.</summary>
        /// <returns>Whether it has one.</returns>
        public static bool TryFindFixedKey(string line, out int key)
        {
            key = 0;
            string name = TABLE.First(row => row.Line == line).FixedKey;
            return name != null && KeyNames.TryFind(name, out key);
        }

        /// <summary>Whether a key is always some line's, so that the player is not shown it for any.</summary>
        public static bool IsFixedKey(int key) => TABLE.Any(row => row.FixedKey == KeyNames.NameOf(key));
    }
}
