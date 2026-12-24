using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>
    /// A list of things to choose from and to trade. Buying and selling say which things there are, what one costs, how
    /// many can be chosen, and what a trade does with them.
    /// </summary>
    internal abstract class ShopSide : IShopSide
    {
        private const int MOST_CHOSEN = 99;

        private readonly IGameRecords records;
        private readonly Action renewBoth;

        // What the lines are about, in the same order.
        private Thing[] offered = Array.Empty<Thing>();

        // Never changed, but replaced: who goes through the lines may choose meanwhile.
        private ShopLine[] lines = Array.Empty<ShopLine>();

        private int selected;

        // What everything chosen costs or brings. It can be more than a line's numbers can hold.
        private long sum;

        private bool isAnyChosen;

        /// <param name="renewBoth">Makes new lines on both sides, after a trade.</param>
        protected ShopSide(IGameRecords records, Action renewBoth)
        {
            this.records = records;
            this.renewBoth = renewBoth;
        }

        public IReadOnlyList<ShopLine> Lines => lines;

        // -1 without lines, as there is no nearest one.
        public int Selected
        {
            get => selected;
            set => selected = Math.Min(lines.Length - 1, Math.Max(0, value));
        }

        public int Total => Numbers.Limited(sum);

        public bool CanTrade => isAnyChosen && CanPay(sum);

        public void Choose(int line, int change)
        {
            if (!IsLine(line))
            {
                return;
            }

            Selected = line;
            ShopLine before = lines[line];
            var chosen = (int)Math.Max(0, Math.Min(MostOf(before), (long)before.Chosen + change));
            if (chosen != before.Chosen)
            {
                var changed = (ShopLine[])lines.Clone();
                changed[line] = WithChosen(before, chosen);
                Show(changed);
            }
        }

        public bool CanChooseMore(int line) => IsLine(line) && lines[line].Chosen < MostOf(lines[line]);

        public void Clear()
        {
            if (isAnyChosen)
            {
                Show(Array.ConvertAll(lines, one => WithChosen(one, 0)));
            }
        }

        public void Trade()
        {
            if (!CanTrade)
            {
                return;
            }

            for (int line = 0; line < lines.Length; line++)
            {
                if (lines[line].Chosen > 0)
                {
                    Hand(offered[line], lines[line].Chosen);
                }
            }

            Pay(sum);
            renewBoth();
        }

        /// <summary>
        /// Makes the lines anew, with nothing chosen. The side stays at the thing that it was at, if that is still
        /// there.
        /// </summary>
        public void Renew(OwnedThings owned)
        {
            string name = selected >= 0 && selected < lines.Length ? lines[selected].Name : null;
            offered = Offers().Where(one => IsOffered(records.Find(one.Name))).ToArray();
            Show(Array.ConvertAll(offered, one => LineOf(one, records.Find(one.Name), owned)));
            Selected = Array.FindLastIndex(lines, one => one.Name == name);
        }

        /// <summary>The things that there may be lines for.</summary>
        protected abstract IEnumerable<Thing> Offers();

        /// <summary>Whether there is a line for a thing.</summary>
        /// <param name="thing">Null when no record has it.</param>
        protected abstract bool IsOffered(GameRecord thing);

        protected abstract int PriceOf(GameRecord thing);

        /// <summary>How many can be chosen of a thing of which there are so many.</summary>
        protected abstract int MostOf(int count);

        protected abstract bool CanPay(long total);

        /// <summary>Hands so many of a thing over to the other one.</summary>
        protected abstract void Hand(Thing thing, int count);

        protected abstract void Pay(long total);

        private int MostOf(ShopLine line) => Math.Min(MOST_CHOSEN, MostOf(line.Count));

        private bool IsLine(int line) => line >= 0 && line < lines.Length;

        private void Show(ShopLine[] shown)
        {
            lines = shown;
            sum = shown.Sum(one => (long)one.Chosen * one.Price);
            isAnyChosen = shown.Any(one => one.Chosen > 0);
        }

        private ShopLine LineOf(Thing thing, GameRecord record, OwnedThings owned) => new ShopLine(
            record.Name, record.Text(RecordWords.DESCRIPTION), thing.Count, PriceOf(record), owned.Of(record.Name), 0);

        private static ShopLine WithChosen(ShopLine line, int chosen) =>
            new ShopLine(line.Name, line.Description, line.Count, line.Price, line.Owned, chosen);
    }
}
