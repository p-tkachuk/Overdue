using System.Collections.Generic;
using System.Globalization;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Shops;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>Paints a side of the screen but for its controls. The places are those of the spec's table.</summary>
    internal sealed class SidePainter
    {
        private const string PICTURES = "graphics/";

        // For a shop without a picture of its own.
        private const string USUAL_PICTURE = PICTURES + "anoxstartup.png";

        private const string HEAD_FONT = "_main12";
        private const string SLOGAN_FONT = "_standardthin";
        private const string SUM_FONT = "prochars2";
        private const string TEXT_FONT = "anox5";

        private readonly IPainter painter;
        private readonly IPanels panels;
        private readonly IGameTexts texts;
        private readonly RowPainter rows;

        public SidePainter(IPainter painter, IPanels panels, IGameTexts texts)
        {
            this.painter = painter;
            this.panels = panels;
            this.texts = texts;
            rows = new RowPainter(painter);
        }

        /// <summary>Adds a side of the shop where it is now; nothing of one that is out of sight.</summary>
        public void Paint(List<Cutout> to, OpenShop shop, ScreenSide side)
        {
            int left = side.IsSelling ? shop.Slide.LeftOfSelling : shop.Slide.LeftOfBuying;
            if (!shop.Slide.IsInSight(left))
            {
                return;
            }

            var pen = new SidePen(painter, panels, to, left, shop.Slide.Top);
            PaintBoxes(pen);
            PaintHead(pen, shop.Shop);
            PaintSums(pen, shop.Party.Money);
            PaintPins(pen);
            PaintTotal(pen, side, shop.Party.Money);
            shop.Faces.Paint(pen);
            PaintSelected(pen, side.List.Selected);
            rows.Paint(pen, side);
        }

        private static void PaintBoxes(in SidePen pen)
        {
            pen.Fill(330, 329, 133, 34, ShopColors.GREY);
            pen.Fill(50, 329, 263, 34, ShopColors.GREY);
            pen.Fill(432, 109, 4, 238, ShopColors.CYAN);

            pen.ThickFrame(50, 20, 413, 40);
            pen.ThickFrame(50, 80, 263, 25);
            pen.ThickFrame(330, 80, 133, 25);
            pen.ThickFrame(30, 397, 280, 45);

            pen.ThinFrame(330, 107, 133, 220);
            pen.ThinFrame(50, 107, 263, 220);
            pen.ThinFrame(330, 329, 133, 34);
            pen.ThinFrame(50, 329, 263, 34);
        }

        private void PaintHead(in SidePen pen, Shop shop)
        {
            IFont font = painter.Font(HEAD_FONT);
            pen.WriteAround(font, shop.Name, 256, 24, ShopColors.CYAN);
            string slogan = shop.Slogan ?? texts.Text("WeReallyNeedASlogan");
            pen.WriteAround(painter.Font(SLOGAN_FONT), slogan, 256, 44, ShopColors.CYAN);

            pen.ThinFrame(483, 20, 128, 128);
            if (shop.Picture == null || !pen.Stretch(PICTURES + shop.Picture, 483, 20, 128, 128))
            {
                pen.Stretch(USUAL_PICTURE, 483, 20, 128, 128);
            }

            pen.Write(font, texts.Text("ItemColumn"), 60, 84, ShopColors.CYAN);
            pen.WriteUpTo(font, "$", 310, 84, ShopColors.CYAN);
            pen.Write(font, "#", 345, 84, ShopColors.CYAN);
            pen.WriteUpTo(font, "$$$", 460, 84, ShopColors.CYAN);
        }

        private void PaintSums(in SidePen pen, int money)
        {
            pen.ThinFrame(360, 345, 101, 15, isLit: true);
            pen.Fill(360, 345, 101, 15, ShopColors.INK);

            pen.ThickFrame(483, 383, 147, 25);
            pen.ThinFrame(483, 410, 147, 24);
            pen.WriteAround(painter.Font(HEAD_FONT), texts.Text("PartyCash"), 556, 388, ShopColors.CYAN);

            pen.ThinFrame(503, 414, 107, 15, isLit: true);
            pen.Fill(503, 414, 107, 15, ShopColors.INK);
            pen.WriteUpTo(painter.Font(SUM_FONT), Number(money), 608, 417, ShopColors.WHITE);
        }

        // What holds the boxes together, and the rim at the left.
        private static void PaintPins(in SidePen pen)
        {
            pen.Picture("shop_nub_1", 465, 319);
            pen.Picture("shop_nub_1", 320, 365);
            pen.Picture("shop_nub_1", 465, 436);
            pen.Picture("shop_nub_2", 465, 275);
            pen.Picture("shop_left_1", 0, 4);
            pen.Picture("shop_left_2", 0, 254);
        }

        private void PaintTotal(in SidePen pen, ScreenSide side, int money)
        {
            int total = side.Goods.Total;
            bool isTooMuch = !side.IsSelling && total > money;
            pen.WriteUpTo(
                painter.Font(SUM_FONT), Number(total), 460, 348, isTooMuch ? ShopColors.RED : ShopColors.GREEN);
        }

        private void PaintSelected(in SidePen pen, ShopLine line)
        {
            if (line == null)
            {
                return;
            }

            IFont font = painter.Font(TEXT_FONT);
            pen.Flow(font, line.Description, 53, 331, 249, 343);
            pen.Write(font, texts.Text("OwnedByParty", line.Owned), 53, 355, ShopColors.WHITE);
        }

        private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
