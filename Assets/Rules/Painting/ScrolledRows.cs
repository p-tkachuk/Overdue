using System;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>
    /// The rows of a control that scrolls, as they are at this moment: the lines of a box of text, or the rows of a
    /// list. It never scrolls above the first row, nor so far that there is room left below the last one.
    /// </summary>
    internal readonly struct ScrolledRows
    {
        /// <summary>The number that stands for no row.</summary>
        public const int NONE = -1;

        private ScrolledRows(Control control, int rowHeight, int shown, int count, bool hasSlider)
        {
            Control = control;
            RowHeight = rowHeight;
            Shown = shown;
            Count = count;
            HasSlider = hasSlider;
        }

        public Control Control { get; }

        public int RowHeight { get; }

        /// <summary>How many rows there is room for.</summary>
        public int Shown { get; }

        /// <summary>How many rows there are.</summary>
        public int Count { get; }

        /// <summary>Whether its scroll bar, if it has one, has a slider.</summary>
        public bool HasSlider { get; }

        /// <summary>How high the control is for the player, whatever its own height says.</summary>
        public int Height => Shown * RowHeight;

        /// <summary>Whether there is a scroll bar: when there are more rows than it has room for.</summary>
        public bool HasBar => Count > Shown;

        /// <summary>The left side of the scroll bar.</summary>
        public int BarLeft => Control.X + Control.Width - ScrollBar.WIDTH;

        /// <summary>The width that the scroll bar takes from the rows; 0 without one.</summary>
        public int BarWidth => HasBar ? ScrollBar.WIDTH : 0;

        /// <summary>The number of the uppermost row that is shown.</summary>
        public int Top => Control is TextBox box ? box.Top : ((RowList)Control).Top;

        /// <summary>The uppermost row when it has scrolled to the end.</summary>
        public int LastTop => Math.Max(0, Count - Shown);

        /// <summary>How many rows a whole page is: one stays to be seen.</summary>
        public int Page => Math.Max(0, Shown - 1);

        /// <returns>False for a control that has no rows.</returns>
        public static bool TryOf(Control control, IPainter painter, out ScrolledRows rows)
        {
            switch (control)
            {
                case TextBox box:
                    rows = new ScrolledRows(box, box.LineHeight, box.Rows, box.Lines.Count, box.HasSlider);
                    return true;
                case RowList list:
                    int rowHeight = HeightOfRow(list, painter);
                    int shown = rowHeight > 0 ? Math.Max(0, list.Height / rowHeight) : 0;
                    rows = new ScrolledRows(list, rowHeight, shown, list.Rows.Count, true);
                    return true;
                default:
                    rows = default;
                    return false;
            }
        }

        /// <param name="rows">Below 0 to go up.</param>
        public void Scroll(int rows) => ScrollTo(Top + rows);

        /// <param name="row">The one that is to be the uppermost.</param>
        public void ScrollTo(int row) => PutTop(Math.Clamp(row, 0, LastTop));

        /// <summary>Scrolls just so far that a row is shown.</summary>
        public void Show(int row)
        {
            int last = Top + Page;
            if (row < Top)
            {
                PutTop(row);
            }
            else if (row > last)
            {
                PutTop(row - Page);
            }
        }

        /// <summary>Whether a row is there and among those shown.</summary>
        public bool IsShown(int row) => row >= 0 && row < Count && row >= Top && row - Top < Shown;

        /// <summary>Where the top of a row is that is shown.</summary>
        public int TopOf(int row) => Control.Y + (row - Top) * RowHeight;

        /// <summary>Whether a pixel is left of the scroll bar, or there is none.</summary>
        public bool IsBeforeBar(Vector2 pixel) => !HasBar || pixel.X < BarLeft;

        /// <summary>The number of the row under a pixel; <see cref="NONE"/> when it is on none.</summary>
        public int RowAt(Vector2 pixel)
        {
            if (Shown <= 0 || !Control.Encloses(Height, pixel) || !IsBeforeBar(pixel))
            {
                return NONE;
            }

            int row = Top + ((int)pixel.Y - Control.Y) / RowHeight;
            return IsShown(row) ? row : NONE;
        }

        private static int HeightOfRow(RowList list, IPainter painter) =>
            list is ListBox box && box.RowHeight != 0 ? box.RowHeight : painter.Font(list.Font)?.Height ?? 0;

        private void PutTop(int row)
        {
            if (Control is TextBox box)
            {
                box.Top = row;
            }
            else
            {
                ((RowList)Control).Top = row;
            }
        }
    }
}
