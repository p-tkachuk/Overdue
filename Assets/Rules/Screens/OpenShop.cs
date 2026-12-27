using System;
using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// A shop whose screen is open: its two sides, which one is shown, and all that the player does there.
    /// </summary>
    internal sealed class OpenShop
    {
        // How many more, or fewer, are wanted with the control key held.
        private const int MANY = 10;

        private static readonly IReadOnlyDictionary<string, Action<SideList>> MOVES =
            new Dictionary<string, Action<SideList>>
            {
                ["DOWNARROW"] = list => list.GoDown(),
                ["MWHEELDOWN"] = list => list.GoDown(),
                ["UPARROW"] = list => list.GoUp(),
                ["MWHEELUP"] = list => list.GoUp(),
                ["PGDN"] = list => list.GoDownAPage(),
                ["PGUP"] = list => list.GoUpAPage(),
                ["HOME"] = list => list.GoToFirst(),
                ["END"] = list => list.GoToLast(),
            };

        private static readonly IReadOnlyDictionary<string, int> CHANGES = new Dictionary<string, int>
        {
            ["+"] = 1,
            ["="] = 1,
            ["RIGHTARROW"] = 1,
            ["-"] = -1,
            ["LEFTARROW"] = -1,
        };

        private readonly ShopSounds sounds;

        public OpenShop(IShopVisit visit, Party party, ShopFaces faces, ShopSounds sounds)
        {
            this.sounds = sounds;
            Shop = visit.Shop;
            Party = party;
            Faces = faces;
            Buying = new ScreenSide(false, visit.Buying, SelectedAnother);
            Selling = new ScreenSide(true, visit.Selling, SelectedAnother);
            Shown = Buying;
            LookAtSelected();
        }

        public Shop Shop { get; }

        public Party Party { get; }

        public ScreenSide Buying { get; }

        public ScreenSide Selling { get; }

        /// <summary>The side that the player works; while it slides sideways, the one that is coming.</summary>
        public ScreenSide Shown { get; private set; }

        /// <summary>Where the sides are. It begins on its way in.</summary>
        public ShopSlide Slide { get; } = new ShopSlide();

        /// <summary>What people think of the line that is selected on the shown side.</summary>
        public ShopFaces Faces { get; }

        /// <summary>A key for the list of the shown side. Any other one does nothing.</summary>
        public void Press(string key, HeldKeys held)
        {
            if (Shown.List.Selected == null)
            {
                return;
            }

            if (MOVES.TryGetValue(key, out Action<SideList> move))
            {
                move(Shown.List);
            }
            else if (CHANGES.TryGetValue(key, out int change))
            {
                bool isMany = (held & HeldKeys.Control) != 0;
                Choose(isMany ? change * MANY : change);
            }
        }

        /// <summary>Selects the line in a row of the shown side, and takes more or fewer of it.</summary>
        public void ChooseIn(int row, int change)
        {
            Shown.List.GoToRow(row);
            Choose(change);
        }

        /// <summary>Chooses nothing any more on the shown side.</summary>
        public void Clear()
        {
            Shown.Goods.Clear();
            sounds.Play(ShopSounds.TRADED);
        }

        /// <summary>Buys or sells what is chosen on the shown side.</summary>
        public void Trade()
        {
            Shown.Goods.Trade();
            Buying.List.Settle();
            Selling.List.Settle();
            LookAtSelected();
            sounds.Play(ShopSounds.TRADED);
        }

        /// <summary>Has the other side slide in.</summary>
        public void SwitchSides()
        {
            Shown = Shown == Buying ? Selling : Buying;
            Slide.GoTo(Shown.IsSelling);
            LookAtSelected();
            sounds.Play(ShopSounds.OTHER_SIDE);
        }

        /// <summary>The player leaves the shop, and the screen slides out.</summary>
        public void Leave()
        {
            Slide.GoOut();
            sounds.Play(ShopSounds.COMES_OR_GOES);
        }

        // Of the selected line. It is heard also when the most is chosen already, or nothing.
        private void Choose(int change)
        {
            Shown.Goods.Choose(Shown.Goods.Selected, change);
            sounds.Play(ShopSounds.CHOSEN);
        }

        private void SelectedAnother()
        {
            LookAtSelected();
            sounds.Play(ShopSounds.SELECTED);
        }

        private void LookAtSelected() => Faces.LookAt(Shown.List.Selected);
    }
}
