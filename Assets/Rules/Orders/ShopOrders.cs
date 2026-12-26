using System;
using Overdue.Asking;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands by which a dialog makes a shop, fills it and opens it.</summary>
    internal sealed class ShopOrders
    {
        private readonly IShops shops;

        public ShopOrders(IShops shops) => this.shops = shops;

        public void AddTo(StoryBook book)
        {
            book.Add("shop_create", 1, (story, call) => shops.Make(story.Story.Shops, call.Text(0)));
            book.Add("shop_set_active", 1, Choose);
            book.Add("shop_add_object", 2, Stock);
            AddForActive(book, "shop_picture", (story, shop, text) => shop.Picture = text);
            AddForActive(book, "shop_slogan", (story, shop, text) => shop.Slogan = text);
            AddForActive(book, "shop_start", (story, shop, text) => story.Shop.Open(text));
        }

        // A command with one text. It does nothing without an active shop.
        private static void AddForActive(StoryBook book, string name, Action<BegunStory, Shop, string> order) =>
            book.Add(name, 1, (story, call) =>
            {
                Shop active = story.Story.Shops.Active;
                if (active != null)
                {
                    order(story, active, call.Text(0));
                }
            });

        private void Choose(BegunStory story, ICall call)
        {
            string name = call.Text(0);
            if (!shops.Choose(story.Story.Shops, name))
            {
                story.Mistakes.Tell(call, "finds no shop", name);
            }
        }

        private void Stock(BegunStory story, ICall call)
        {
            string name = call.Text(0);
            if (!shops.Stock(story.Story.Shops, name, call.Whole(1)))
            {
                story.Mistakes.Tell(call, "finds no such thing, or no active shop, for", name);
            }
        }
    }
}
