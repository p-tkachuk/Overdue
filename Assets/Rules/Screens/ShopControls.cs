using System.Linq;
using Overdue.Files;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>
    /// The controls of both sides on the board: they slide along, are dim when they cannot be used, and the one that
    /// the player points at has the keys.
    /// </summary>
    internal sealed class ShopControls
    {
        private readonly IControlBoard board;
        private readonly OpenShop shop;
        private readonly ShopSounds sounds;
        private readonly SideControls buying;
        private readonly SideControls selling;
        private Control pointedAt;

        /// <summary>Puts them on the board.</summary>
        public ShopControls(IControlBoard board, OpenShop shop, IGameTexts texts, ShopSounds sounds)
        {
            this.board = board;
            this.shop = shop;
            this.sounds = sounds;
            buying = new SideControls(shop, shop.Buying, texts, Refresh);
            selling = new SideControls(shop, shop.Selling, texts, Refresh);
            foreach (SideButton one in buying.All.Concat(selling.All))
            {
                board.Add(one.Button);
            }

            Follow();
            Refresh();
        }

        /// <summary>
        /// What the line of help says of the control that the player pointed at in the last frame; null for none.
        /// </summary>
        public string Help => pointedAt == null
            ? null
            : buying.All.Concat(selling.All).FirstOrDefault(one => one.Button == pointedAt)?.Help;

        /// <summary>One frame, behind the slide: the player points and clicks.</summary>
        public void Frame()
        {
            Follow();
            Refresh();
            board.Frame(!shop.Slide.IsWayOut);
            Point();
        }

        /// <summary>Gives a key to the control that the player points at.</summary>
        /// <returns>Whether it was for that one.</returns>
        public bool Offer(string key, HeldKeys held) => board.Offer(key, held);

        /// <summary>
        /// Finds out what can be used now. On the way out nothing changes: the screen goes as it looked.
        /// </summary>
        public void Refresh()
        {
            if (!shop.Slide.IsWayOut)
            {
                Refresh(buying);
                Refresh(selling);
            }

            TakeKeys();
        }

        private void Refresh(SideControls side)
        {
            bool isForPlayer = side.Side == shop.Shown && !shop.Slide.IsUnderway;
            foreach (SideButton one in side.All)
            {
                one.Refresh(isForPlayer);
            }
        }

        private void Follow()
        {
            foreach (SideButton one in buying.All)
            {
                one.Follow(shop.Slide.LeftOfBuying, shop.Slide.Top);
            }

            foreach (SideButton one in selling.All)
            {
                one.Follow(shop.Slide.LeftOfSelling, shop.Slide.Top);
            }
        }

        // A click may just have made the control dim that he points at. He has come to it all the same.
        private void Point()
        {
            Control before = pointedAt;
            pointedAt = board.PointedAt;
            if (pointedAt == null)
            {
                board.WithKeys = null;
            }
            else if (pointedAt != before)
            {
                sounds.Play(ShopSounds.POINTED);
                board.WithKeys = pointedAt;
            }

            TakeKeys();
        }

        // From a control with which nothing can be done.
        private void TakeKeys()
        {
            if (board.WithKeys != null && (shop.Slide.IsWayOut || board.WithKeys.IsDim))
            {
                board.WithKeys = null;
            }
        }
    }
}
