using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>All windows and switches that were read, by their numbers.</summary>
    internal sealed class Entries
    {
        private readonly Dictionary<int, Entry> all = new Dictionary<int, Entry>();

        // The numbers of those that go as the level is left.
        private readonly HashSet<int> ofLevel = new HashSet<int>();

        /// <summary>Puts one in the place of the one with its number.</summary>
        /// <param name="lasts">Whether it stays from level to level.</param>
        public void Put(Entry entry, bool lasts)
        {
            all[entry.Number] = entry;
            if (lasts)
            {
                ofLevel.Remove(entry.Number);
            }
            else
            {
                ofLevel.Add(entry.Number);
            }
        }

        public bool Has(int number) => all.ContainsKey(number);

        /// <summary>Null when there is none.</summary>
        public Entry Find(int number) => all.TryGetValue(number, out Entry entry) ? entry : null;

        /// <summary>Null when there is none, or a switch.</summary>
        public WindowEntry FindWindow(int number) => Find(number) as WindowEntry;

        /// <summary>Lets go of all that do not last.</summary>
        public void ForgetLevel()
        {
            foreach (int number in ofLevel.ToArray())
            {
                all.Remove(number);
            }

            ofLevel.Clear();
        }
    }
}
