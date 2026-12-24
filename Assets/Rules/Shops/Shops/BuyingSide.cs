using System;
using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>What a shop sells to the party.</summary>
    internal sealed class BuyingSide : ShopSide
    {
        // Of anything else the shop never runs out, whatever the count is.
        private const int ONLY_ONE = 1;

        private readonly Shop shop;
        private readonly Party party;
        private readonly IThings things;

        public BuyingSide(Shop shop, Party party, IGameRecords records, IThings things, Action renewBoth)
            : base(records, renewBoth)
        {
            this.shop = shop;
            this.party = party;
            this.things = things;
        }

        protected override IEnumerable<Thing> Offers() => shop.Things;

        protected override bool IsOffered(GameRecord thing) => thing != null;

        protected override int PriceOf(GameRecord thing) => thing.Whole(RecordWords.BUYING_PRICE);

        protected override int MostOf(int count) => count == ONLY_ONE ? ONLY_ONE : int.MaxValue;

        protected override bool CanPay(long total) => total <= party.Money;

        protected override void Hand(Thing thing, int count)
        {
            things.Give(party, thing.Name, count);
            if (thing.Count == ONLY_ONE)
            {
                shop.Things.Remove(thing);
            }
        }

        protected override void Pay(long total) => party.Money = Numbers.Limited(party.Money - total);
    }
}
