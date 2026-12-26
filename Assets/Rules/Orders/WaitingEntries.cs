using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>
    /// The entries of the dialogs that wait for the end of something, one for each person, in the order of the people's
    /// numbers. Looking for those that are due makes no garbage.
    /// </summary>
    internal sealed class WaitingEntries
    {
        private readonly Level level;
        private readonly Func<Entity, int> finished;
        private readonly List<WaitingEntry> waiting = new List<WaitingEntry>();
        private readonly List<WaitingEntry> due = new List<WaitingEntry>();

        /// <param name="finished">The count that goes up when what they wait for is over.</param>
        public WaitingEntries(Level level, Func<Entity, int> finished)
        {
            this.level = level;
            this.finished = finished;
        }

        /// <summary>Has an entry wait from now on, in place of the one that waits for the same person.</summary>
        public void Set(Entity who, string entry)
        {
            var next = new WaitingEntry(who, entry, finished(who));
            int index = 0;
            while (index < waiting.Count && waiting[index].Who.Number < who.Number)
            {
                index++;
            }

            if (index < waiting.Count && waiting[index].Who == who)
            {
                waiting[index] = next;
            }
            else
            {
                waiting.Insert(index, next);
            }
        }

        /// <summary>Notes which are due now, and forgets those of people who are gone.</summary>
        public void FindDue()
        {
            due.Clear();
            int index = 0;
            while (index < waiting.Count)
            {
                WaitingEntry entry = waiting[index];
                if (!IsThere(entry.Who))
                {
                    waiting.RemoveAt(index);
                    continue;
                }

                if (finished(entry.Who) > entry.Count)
                {
                    due.Add(entry);
                }

                index++;
            }
        }

        /// <summary>Runs those that were due. Each is forgotten before it runs.</summary>
        public void RunDue(IRequests requests)
        {
            for (int index = 0; index < due.Count; index++)
            {
                // One that ran before may have given another entry, taken somebody away or left the level.
                WaitingEntry entry = due[index];
                if (waiting.Remove(entry) && IsThere(entry.Who))
                {
                    requests.RunEntry(entry.Entry);
                }
            }
        }

        public void Clear() => waiting.Clear();

        private bool IsThere(Entity who) => level.Find(who.Number) == who;
    }
}
