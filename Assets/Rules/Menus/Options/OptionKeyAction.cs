using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Menus
{
    /// <summary>
    /// Something that the player does with a key, and the three places for its keys. He fills the first two; the third
    /// is for a button of the mouse, which only a file can have put there.
    /// </summary>
    internal sealed class OptionKeyAction
    {
        private const int PLACES = 3, FREE_PLACES = 2;

        // There is no key that he gave last.
        private const int NONE = -1;

        private string[] keys = NoKeys();
        private string[] before = NoKeys();

        // The place of the key that he gave last.
        private int last = NONE;

        /// <summary>The names of the keys, each empty where there is none.</summary>
        public IReadOnlyList<string> Keys => keys;

        /// <summary>Whether a key is not in the place where it was at first.</summary>
        public bool HasChange => !keys.SequenceEqual(before, StringComparer.OrdinalIgnoreCase);

        /// <summary>The setup opens, and it has these keys.</summary>
        public void Begin(IEnumerable<string> names)
        {
            GoTo(names);
            before = keys.ToArray();
        }

        /// <summary>It gets all three keys at once.</summary>
        public void GoTo(IEnumerable<string> names)
        {
            keys = names.ToArray();
            last = NONE;
        }

        public void Clear() => GoTo(NoKeys());

        /// <summary>Another action gets a key, or this one: it is no longer here.</summary>
        public void Lose(string key)
        {
            for (int place = 0; place < keys.Length; place++)
            {
                if (OptionWays.IsSame(keys[place], key))
                {
                    keys[place] = string.Empty;
                    last = NONE;
                }
            }
        }

        /// <summary>It gets a key that nobody has. The first two places take turns.</summary>
        public void Take(string key)
        {
            last = last == NONE ? FirstFree() : (last + 1) % FREE_PLACES;
            keys[last] = key;
        }

        private static string[] NoKeys() => Enumerable.Repeat(string.Empty, PLACES).ToArray();

        private int FirstFree() => Math.Max(0, Array.FindIndex(keys, 0, FREE_PLACES, key => key.Length == 0));
    }
}
