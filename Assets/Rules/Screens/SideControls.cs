using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>Makes the controls of one side: three for each row, and those under the list.</summary>
    internal sealed class SideControls
    {
        private const int ROWS_TOP = 110;
        private const int ROW_HEIGHT = 22;
        private const int LINE_WIDTH = 250;
        private const int SMALL = 16;
        private const int ARROW = 32;
        private const int BAR_WIDTH = 96;
        private const int BAR_HEIGHT = 16;
        private const string BAR_FONT = "_standardthin";
        private const string ENDING = ".tga";

        private readonly OpenShop shop;
        private readonly ScreenSide side;
        private readonly IGameTexts texts;
        private readonly Action refresh;
        private readonly List<SideButton> all = new List<SideButton>();

        /// <param name="refresh">Asked after every click, as it may change what else can be used.</param>
        public SideControls(OpenShop shop, ScreenSide side, IGameTexts texts, Action refresh)
        {
            this.shop = shop;
            this.side = side;
            this.texts = texts;
            this.refresh = refresh;
            for (int row = 0; row < SideList.ROWS; row++)
            {
                AddRow(row);
            }

            AddArrows();
            AddBars();
        }

        public ScreenSide Side => side;

        public IReadOnlyList<SideButton> All => all;

        private void AddRow(int row)
        {
            SideList list = side.List;
            int top = ROWS_TOP + ROW_HEIGHT * row;
            Add(
                new PushButton(60, top) { Width = LINE_WIDTH, Height = SMALL, IsUnseen = true },
                () => list.In(row) != null, () => list.GoToRow(row), () => OfThing(row, "SelectShopItem"));
            Add(
                Small(360, top, SMALL, "shop_add"), () => side.Goods.CanChooseMore(list.First + row),
                () => shop.ChooseIn(row, 1), () => OfThing(row, "AddToYourShoppingCart", "AddToYourSellList"));
            Add(
                Small(380, top, SMALL, "shop_rem"), () => list.In(row)?.Chosen > 0, () => shop.ChooseIn(row, -1),
                () => OfThing(row, "RemoveFromYourShoppingCart", "RemoveFromYourSellList"));
        }

        private void AddArrows()
        {
            SideList list = side.List;
            Add(
                Small(278, 330, ARROW, "shop_pgdn"), () => list.HasLinesBelow, list.TurnOn,
                () => texts.Text(OfSide("NextSalePage", "NextInventoryPage")));
            Add(
                Small(246, 330, ARROW, "shop_pgup"), () => list.HasLinesAbove, list.TurnBack,
                () => texts.Text(OfSide("PreviousSalePage", "PreviousInventoryPage")));
        }

        private void AddBars()
        {
            Add(Bar(510, 447, "ShopExitBar"), null, shop.Leave, () => texts.Text("ExitShop", shop.Shop.Name));
            Add(Bar(349, 413, "ShopResetBar"), null, shop.Clear, () => texts.Text("ResetYourSelections"));
            Add(
                Bar(365, 376, OfSide("BuyBar", "SellBar")), () => side.Goods.CanTrade, shop.Trade,
                () => texts.Text(OfSide("BuyTheItemsYouHaveSelected", "SellTheItemsYouHaveSelected")));
            Add(
                Bar(510, 330, OfSide("SwitchToSellBar", "SwitchToBuyBar")), null, shop.SwitchSides,
                () => texts.Text(OfSide("SwitchTheShopToSellMode", "SwitchTheShopToBuyMode")));
        }

        private void Add(PushButton button, Func<bool> isUseful, Action act, Func<string> help)
        {
            button.Clicked = () =>
            {
                act();
                refresh();
            };
            all.Add(new SideButton(button, isUseful, help));
        }

        private static PushButton Small(int left, int top, int size, string name)
        {
            string picture = ShopPictures.SHOP + name;
            return new PushButton(left, top)
            {
                Width = size,
                Height = size,
                Picture = picture + ENDING,
                BrightPicture = picture + "_hot" + ENDING,
                DimPicture = picture + "_dim" + ENDING,
                PressedPicture = picture + "_push" + ENDING,
            };
        }

        private PushButton Bar(int left, int top, string text)
        {
            const string PICTURE = ShopPictures.BARS + "fs_bar";
            return new PushButton(left, top)
            {
                Width = BAR_WIDTH,
                Height = BAR_HEIGHT,
                Text = texts.Text(text),
                Font = BAR_FONT,
                Picture = PICTURE + ENDING,
                BrightPicture = PICTURE + "mo" + ENDING,
                DimPicture = PICTURE + "dk" + ENDING,
                PressedPicture = PICTURE + "hi" + ENDING,
            };
        }

        private string OfSide(string buying, string selling) => side.IsSelling ? selling : buying;

        private string OfThing(int row, string buying, string selling = null) =>
            texts.Text(OfSide(buying, selling ?? buying), side.List.In(row)?.Name);
    }
}
