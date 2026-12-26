using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>The lists of texts, each with a number, that dialogs make for themselves.</summary>
    internal sealed class TextLists
    {
        // By their numbers, from 1 on. Null where none is.
        private readonly List<List<(string Text, double Number)>> lists = new List<List<(string, double)>>();

        /// <returns>The number of a new one, which is the lowest that is free.</returns>
        public int Make()
        {
            var made = new List<(string, double)>();
            int free = lists.IndexOf(null);
            if (free < 0)
            {
                lists.Add(made);
                return lists.Count;
            }

            lists[free] = made;
            return free + 1;
        }

        public void Drop(int number)
        {
            if (Find(number) != null)
            {
                lists[number - 1] = null;
            }
        }

        /// <summary>One by its number; null for none.</summary>
        public List<(string Text, double Number)> Find(int number) =>
            number >= 1 && number <= lists.Count ? lists[number - 1] : null;
    }
}
