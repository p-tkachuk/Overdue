using System;
using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>What a shop takes from the party.</summary>
    internal sealed class SellingSide : ShopSide
    {
        private readonly Party party;

        public SellingSide(Party party, IGameRecords records, Action renewBoth)
            : base(records, renewBoth)
        {
            this.party = party;
        }

        protected override IEnumerable<Thing> Offers() => party.Things;

        protected override bool IsOffered(GameRecord thing) =>
            thing != null && thing.Whole(RecordWords.BUYING_PRICE) != 0;

        protected override int PriceOf(GameRecord thing) => thing.Says(RecordWords.SELLING_PRICE)
            ? thing.Whole(RecordWords.SELLING_PRICE)
            : thing.Whole(RecordWords.BUYING_PRICE) / 2;

        protected override int MostOf(int count) => count;

        protected override bool CanPay(long total) => true;

        protected override void Hand(Thing thing, int count)
        {
            thing.Count -= count;
            if (thing.Count <= 0)
            {
                party.Things.Remove(thing);
            }
        }

        protected override void Pay(long total) => party.Money = Numbers.Limited(party.Money + total);
    }
}
