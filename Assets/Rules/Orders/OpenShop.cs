using Overdue.Asking;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The shop that a dialog has opened, and what comes when the player leaves it.</summary>
    internal sealed class OpenShop
    {
        private readonly Story story;
        private readonly IShops shops;
        private readonly IRequests requests;

        // The entry of the dialogs for the moment when the open shop is left.
        private string following;

        public OpenShop(Story story, IShops shops, IRequests requests)
        {
            this.story = story;
            this.shops = shops;
            this.requests = requests;
        }

        /// <summary>Null while no shop is open.</summary>
        public IShopVisit Visit { get; private set; }

        /// <summary>Opens the active shop. One with nothing to trade is left at once.</summary>
        /// <param name="entry">Runs when it is left.</param>
        public void Open(string entry)
        {
            Visit = shops.Visit(story);
            following = entry;
            if (Visit == null)
            {
                Close();
            }
        }

        /// <summary>The player leaves. Nothing happens when no shop is open.</summary>
        public void Leave()
        {
            if (Visit != null)
            {
                Close();
            }
        }

        // The entry comes last: it can open the next shop.
        private void Close()
        {
            string entry = following;
            shops.Leave(story.Shops);
            Visit = null;
            following = null;
            requests.RunEntry(entry);
        }
    }
}
