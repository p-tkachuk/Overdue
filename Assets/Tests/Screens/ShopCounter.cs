using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up shop: two sides whose rules of trade are simpler than the real ones. What has a count of 1 is gone
    /// when it is bought, and everything that is sold. What is bought comes in front of what can be sold.
    /// </summary>
    internal sealed class ShopCounter : IShopVisit
    {
        public ShopCounter(Party party)
        {
            Sells = new Counter(party, null);
            Buys = new Counter(party, Sells);
        }

        public Shop Shop { get; } = new Shop("Ropes") { Picture = "ropes.png", Slogan = "Knots" };

        public IShopSide Buying => Buys;

        public IShopSide Selling => Sells;

        public Counter Buys { get; }

        public Counter Sells { get; }

        internal sealed class Counter : IShopSide
        {
            private readonly Party party;
            private readonly Counter other;
            private readonly bool isSelling;
            private List<ShopLine> lines = new List<ShopLine>();
            private int selected = -1;

            /// <param name="other">Where goes what is traded; null when that is the shop.</param>
            public Counter(Party party, Counter other)
            {
                this.party = party;
                this.other = other;
                isSelling = other == null;
            }

            public IReadOnlyList<ShopLine> Lines => lines;

            public int Selected
            {
                get => selected;
                set => selected = Math.Max(lines.Count == 0 ? -1 : 0, Math.Min(lines.Count - 1, value));
            }

            public int Total => lines.Sum(one => one.Cost);

            public bool CanTrade => lines.Any(one => one.Chosen > 0) && (isSelling || Total <= party.Money);

            /// <summary>Adds a line, and is at the first one again.</summary>
            public Counter Put(string name, int count = 100, int price = 10, int owned = 0)
            {
                lines.Add(new ShopLine(name, "About " + name, count, price, owned, 0));
                selected = 0;
                return this;
            }

            /// <summary>Adds lines "L0", "L1" and so on, up to so many.</summary>
            public Counter Fill(int count)
            {
                while (lines.Count < count)
                {
                    Put("L" + lines.Count);
                }

                return this;
            }

            public void Choose(int line, int change)
            {
                if (line < 0 || line >= lines.Count)
                {
                    return;
                }

                selected = line;
                lines = lines.ToList();
                lines[line] = With(lines[line], Math.Max(0, Math.Min(Most(line), lines[line].Chosen + change)));
            }

            public bool CanChooseMore(int line) =>
                line >= 0 && line < lines.Count && lines[line].Chosen < Most(line);

            public void Clear() => lines = lines.Select(one => With(one, 0)).ToList();

            public void Trade()
            {
                if (!CanTrade)
                {
                    return;
                }

                party.Money += isSelling ? Total : -Total;
                other?.lines.InsertRange(0, lines.Where(one => one.Chosen > 0).Select(one => With(one, 0)));
                other?.Stay(lines.Count(one => one.Chosen > 0));
                string name = lines[selected].Name;
                lines = lines.Where(one => one.Chosen == 0 || !isSelling && one.Count > 1)
                    .Select(one => With(one, 0)).ToList();
                Selected = lines.FindIndex(one => one.Name == name);
            }

            // The same line is selected although so many came in front of it.
            private void Stay(int count) => Selected = selected < 0 ? 0 : selected + count;

            private int Most(int line) => isSelling || lines[line].Count == 1 ? lines[line].Count : 99;

            private static ShopLine With(ShopLine line, int chosen) =>
                new ShopLine(line.Name, line.Description, line.Count, line.Price, line.Owned, chosen);
        }
    }
}
