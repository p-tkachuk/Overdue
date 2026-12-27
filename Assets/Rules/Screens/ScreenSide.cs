using System;
using Overdue.Shops;

namespace Overdue.Screens
{
    /// <summary>One of the two sides of the screen, buying or selling.</summary>
    internal sealed class ScreenSide
    {
        /// <param name="selectedAnother">Asked whenever the player has got to another line of it.</param>
        public ScreenSide(bool isSelling, IShopSide goods, Action selectedAnother)
        {
            IsSelling = isSelling;
            Goods = goods;
            List = new SideList(goods, selectedAnother);
        }

        public bool IsSelling { get; }

        /// <summary>What is traded here, with what the player has chosen of it.</summary>
        public IShopSide Goods { get; }

        /// <summary>What of it is in sight.</summary>
        public SideList List { get; }
    }
}
