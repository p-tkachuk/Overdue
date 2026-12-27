using System.Globalization;
using System.Numerics;
using Overdue.Painting;
using Overdue.Shops;

namespace Overdue.Screens
{
    /// <summary>Paints the ten rows of a side. The places are those of the spec's table.</summary>
    internal sealed class RowPainter
    {
        private const int TOP = 107;
        private const int HEIGHT = 22;

        // The mark of the selected line: how far it is below the top of its row, and how high.
        private const int MARK_TOP = 3;
        private const int MARK_HEIGHT = 16;

        private const string NAME_FONT = "anoxthin";
        private const string NUMBER_FONT = "prochars3";
        private const string LAST_PIECE_FONT = "_anox6";
        private const string LAST_PIECE = "@";

        private readonly IPainter painter;

        public RowPainter(IPainter painter) => this.painter = painter;

        public void Paint(in SidePen pen, ScreenSide side)
        {
            for (int row = 0; row < SideList.ROWS; row++)
            {
                int top = TOP + HEIGHT * row;
                ShopLine line = side.List.In(row);
                PaintBoxes(pen, top, line != null);
                if (line != null)
                {
                    PaintLine(pen, top, line, side.List.IsSelected(row), !side.IsSelling && line.Count == 1);
                }

                if (row < SideList.ROWS - 1)
                {
                    pen.Fill(51.5f, top + 21.5f, 260, 1, ShopColors.DARK);
                }
            }
        }

        private static void PaintBoxes(in SidePen pen, int top, bool hasLine)
        {
            pen.Fill(353.5f, top + 10.5f, 28, 3, hasLine ? ShopColors.CYAN : ShopColors.DARK);
            pen.ThinFrame(335, top + 4, 20, 15, hasLine);
            pen.Fill(335, top + 4, 20, 15, ShopColors.INK);
            pen.ThinFrame(400, top + 4, 60, 15, hasLine);
            pen.Fill(400, top + 4, 60, 15, ShopColors.INK);
        }

        private void PaintLine(in SidePen pen, int top, ShopLine line, bool isSelected, bool isLastPiece)
        {
            if (isSelected)
            {
                pen.Fill(60, top + MARK_TOP, 250, MARK_HEIGHT, ShopColors.CYAN);
            }

            Vector4 color = isSelected ? ShopColors.INK : ShopColors.CYAN;
            IFont names = painter.Font(NAME_FONT);
            IFont numbers = painter.Font(NUMBER_FONT);
            int priceTop = top + MARK_TOP + 1 + Above(numbers, MARK_HEIGHT);
            pen.Write(names, line.Name, 62, top + MARK_TOP + 1 + Above(names, MARK_HEIGHT), color);
            pen.WriteUpTo(numbers, "$" + Number(line.Price), 308, priceTop, color);
            if (isLastPiece)
            {
                pen.Write(painter.Font(LAST_PIECE_FONT), LAST_PIECE, 52, priceTop, ShopColors.CYAN);
            }

            int sumTop = top + 1 + Above(numbers, HEIGHT);
            pen.WriteUpTo(numbers, Number(line.Chosen), 355, sumTop, ShopColors.CYAN);
            pen.WriteUpTo(numbers, Number(line.Cost), 460, sumTop, ShopColors.CYAN);
        }

        // What is free above a text in the middle of a height.
        private static int Above(IFont font, int height) => font == null ? 0 : (height - font.Height) / 2;

        private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
