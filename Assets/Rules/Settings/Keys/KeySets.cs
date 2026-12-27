using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>
    /// The sets of the keys' lines, one over the other. The topmost is in use, and is the one to bind in.
    /// </summary>
    internal sealed class KeySets : IKeyBinder
    {
        private const int MOST = 4;

        private readonly List<KeyLines> sets = new List<KeyLines> { new KeyLines() };

        /// <summary>The set under all others, which is always the same one.</summary>
        public KeyLines First => sets[0];

        /// <summary>The number of the set in use, counted from 0.</summary>
        public int InUse => sets.Count - 1;

        /// <summary>A key's line in a set; empty when there is no such line, key or set.</summary>
        public string Line(int set, int key) =>
            set >= 0 && set < sets.Count && IsKey(key) ? sets[set][key] : string.Empty;

        /// <summary>Gives a key a line in the set in use; a number that no key can have does nothing.</summary>
        public void Bind(int key, string line)
        {
            if (IsKey(key))
            {
                sets[InUse][key] = line;
            }
        }

        public void UnbindAll() => sets[InUse].Clear();

        /// <summary>Puts a copy of the set in use over it.</summary>
        /// <returns>False when there are too many already.</returns>
        public bool Push()
        {
            if (sets.Count == MOST)
            {
                return false;
            }

            var copy = new KeyLines();
            copy.CopyFrom(sets[InUse]);
            sets.Add(copy);
            return true;
        }

        /// <summary>Takes a set away, whether or not others lie over it.</summary>
        /// <returns>False for the first, which stays, and for one that is not there.</returns>
        public bool Remove(int set)
        {
            if (set <= 0 || set >= sets.Count)
            {
                return false;
            }

            sets.RemoveAt(set);
            return true;
        }

        /// <summary>Takes all sets but the first away.</summary>
        public void RemoveOthers() => sets.RemoveRange(1, InUse);

        private static bool IsKey(int number) => number >= 0 && number < KeyNames.COUNT;
    }
}
