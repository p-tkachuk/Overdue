using System;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>Makes shops and opens them.</summary>
    internal sealed class ShopRules : IShops
    {
        private readonly IGameRecords records;
        private readonly IThings things;

        public ShopRules(IGameRecords records, IThings things)
        {
            this.records = records;
            this.things = things;
        }

        public void Make(ShopStock shops, string name)
        {
            if (shops != null && !string.IsNullOrEmpty(name))
            {
                shops.All.Add(new Shop(name));
            }
        }

        public bool Choose(ShopStock shops, string name)
        {
            Shop shop = string.IsNullOrEmpty(name) ? null : shops?.Find(name);
            if (shop == null)
            {
                return false;
            }

            shops.Active = shop;
            return true;
        }

        public bool Stock(ShopStock shops, string thing, int count)
        {
            GameRecord record = string.IsNullOrEmpty(thing) ? null : records.Find(thing);
            if (shops?.Active == null || record == null)
            {
                return false;
            }

            Thing known = shops.Active.Things.FirstOrDefault(
                one => string.Equals(one.Name, record.Name, StringComparison.OrdinalIgnoreCase));
            if (known == null)
            {
                shops.Active.Things.Add(new Thing(record.Name, count));
            }
            else
            {
                known.Count = Numbers.Limited((long)known.Count + count);
            }

            return true;
        }

        public IShopVisit Visit(Story story)
        {
            if (story?.Shops.Active == null)
            {
                return null;
            }

            var visit = new ShopVisit(story.Shops.Active, story.Party, records, things);
            return visit.Buying.Lines.Count == 0 && visit.Selling.Lines.Count == 0 ? null : visit;
        }

        public void Leave(ShopStock shops)
        {
            if (shops?.Active != null)
            {
                shops.All.Remove(shops.Active);
                shops.Active = null;
            }
        }
    }
}
