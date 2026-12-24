using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>A visit: both sides of a shop, which have new lines after each trade on one of them.</summary>
    internal sealed class ShopVisit : IShopVisit
    {
        private readonly Party party;
        private readonly BuyingSide buying;
        private readonly SellingSide selling;

        public ShopVisit(Shop shop, Party party, IGameRecords records, IThings things)
        {
            Shop = shop;
            this.party = party;
            buying = new BuyingSide(shop, party, records, things, Renew);
            selling = new SellingSide(party, records, Renew);
            Renew();
        }

        public Shop Shop { get; }

        public IShopSide Buying => buying;

        public IShopSide Selling => selling;

        private void Renew()
        {
            var owned = new OwnedThings(party);
            buying.Renew(owned);
            selling.Renew(owned);
        }
    }
}
