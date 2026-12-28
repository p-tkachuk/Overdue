using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints lists of both kinds.</summary>
    internal sealed class ListPainter
    {
        // How far the title stands above the rows and from the left side, and what of the width it leaves free.
        private const int UNDER_TITLE = 2;
        private const int BEFORE_TITLE = 2;
        private const int BESIDE_TITLE = 4;

        // The same for the text of a list box, and how far it stands below the top of a row as high as the font.
        private const int BEFORE_TEXT = 5;
        private const int BESIDE_TEXT = 10;
        private const int ABOVE_TEXT = 1;

        // The same for the columns of a pick list. Only the first one leaves anything free.
        private const int BEFORE_COLUMN = 2;
        private const int BESIDE_FIRST_COLUMN = 4;

        private static readonly Vector4 POINTED_AT = ControlColors.Of(0, 112, 127, 255);

        private readonly IPainter painter;
        private readonly ScrollBarPainter bars;

        public ListPainter(IPainter painter, ScrollBarPainter bars)
        {
            this.painter = painter;
            this.bars = bars;
        }

        /// <param name="barLook">Null for the usual one.</param>
        public void Paint(List<Cutout> to, RowList list, in ControlUse use, BarLook barLook)
        {
            ScrolledRows.TryOf(list, painter, out ScrolledRows rows);
            IFont font = painter.Font(list.Font);
            bool isInUse = use.IsPointedAt || use.HasKeys;
            var box = list as ListBox;
            if (!string.IsNullOrEmpty(box?.Frame))
            {
                PaintTitle(to, box, font, isInUse);
                painter.Frame(to, box.Frame, new Vector2(box.X, box.Y), new Vector2(box.Width, rows.Height));
            }

            if (box != null || isInUse)
            {
                Fill(to, rows, list.Chosen, list.ChosenColor);
            }

            if (box != null && box.PointedAt != box.Chosen && rows.IsShown(box.PointedAt)
                && !box.Rows[box.PointedAt].IsDim)
            {
                Fill(to, rows, box.PointedAt, POINTED_AT);
            }

            if (font != null)
            {
                PaintTexts(to, list, rows, font);
            }

            bars.Paint(to, rows, use, barLook, box?.Frame);
        }

        private static void PaintTitle(List<Cutout> to, ListBox box, IFont font, bool isBright)
        {
            if (!string.IsNullOrEmpty(box.Title))
            {
                font?.Cut(
                    to, box.Title, box.X + BEFORE_TITLE, box.Y - UNDER_TITLE - font.Height, box.Width - BESIDE_TITLE,
                    ControlColors.OfText(null, isBright, false));
            }
        }

        // Up to the scroll bar. A row that is not shown is left out.
        private static void Fill(List<Cutout> to, in ScrolledRows rows, int row, in Vector4 color)
        {
            if (rows.IsShown(row))
            {
                int left = rows.Control.X;
                int top = rows.TopOf(row);
                ColorFill.Add(
                    to, left, top, left + rows.Control.Width - rows.BarWidth, top + rows.RowHeight, color);
            }
        }

        private static void PaintTexts(List<Cutout> to, RowList list, in ScrolledRows rows, IFont font)
        {
            // Rounded towards 0, and below that for a font that is higher than the row.
            int middle = (rows.RowHeight - font.Height) / 2;
            ListColumns columns = list is PickList pick ? new ListColumns(pick, rows.BarWidth) : default;
            for (int shown = 0; shown < rows.Shown; shown++)
            {
                int number = list.Top + shown;
                if (!rows.IsShown(number))
                {
                    continue;
                }

                ListRow row = list.Rows[number];
                Vector4 color = ControlColors.OfText(
                    list.TextColor, number == list.Chosen, list.IsDim || row.IsDim);
                int top = rows.TopOf(number);
                if (list is PickList)
                {
                    PaintCells(to, row, columns, font, list.X, top, color);
                }
                else if (row.Cells.Length > 0 && !string.IsNullOrEmpty(row.Cells[0]))
                {
                    font.Cut(
                        to, row.Cells[0], list.X + BEFORE_TEXT, top + ABOVE_TEXT + middle,
                        list.Width - BESIDE_TEXT - rows.BarWidth, color);
                }
            }
        }

        private static void PaintCells(
            List<Cutout> to, ListRow row, in ListColumns columns, IFont font, int left, int top, in Vector4 color)
        {
            int cells = Math.Min(row.Cells.Length, columns.Count);
            for (int column = 0; column < cells; column++)
            {
                int width = columns.WidthOf(column);
                if (!string.IsNullOrEmpty(row.Cells[column]))
                {
                    int room = column == 0 ? width - BESIDE_FIRST_COLUMN : width;
                    font.Cut(to, row.Cells[column], left + BEFORE_COLUMN, top, room, color);
                }

                left += width;
            }
        }
    }
}
