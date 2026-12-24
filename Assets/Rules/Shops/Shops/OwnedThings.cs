using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>
    /// How many things of each name the party has at one moment, as <see cref="Party.Owned"/> counts them. Counted once
    /// for all lines, and without an error when a save has more of them than a number can hold.
    /// </summary>
    internal sealed class OwnedThings
    {
        private readonly Dictionary<string, long> counts =
            new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        public OwnedThings(Party party)
        {
            foreach (Thing thing in party.Things.Concat(party.Everybody.SelectMany(one => one.Worn)))
            {
                if (thing.Name != null)
                {
                    counts.TryGetValue(thing.Name, out long before);
                    counts[thing.Name] = before + thing.Count;
                }
            }
        }

        public int Of(string name) => counts.TryGetValue(name, out long count) ? Numbers.Limited(count) : 0;
    }
}
