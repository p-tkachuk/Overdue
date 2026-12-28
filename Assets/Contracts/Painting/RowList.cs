using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>One row of a list.</summary>
    public sealed class ListRow
    {
        /// <param name="cells">What stands in it, column by column.</param>
        public ListRow(params string[] cells)
        {
            Cells = cells;
        }

        public string[] Cells { get; }

        /// <summary>It is faint, and a click on it does nothing.</summary>
        public bool IsDim { get; set; }
    }

    /// <summary>
    /// A list of rows of which one can be chosen, with a bar at its right to scroll them when there are more than it
    /// has room for. A row is as high as the font, unless a <see cref="ListBox"/> says otherwise. A list is only as
    /// high as the whole rows that fit into its height, whatever <see cref="Control.Height"/> says.
    /// </summary>
    public abstract class RowList : Control
    {
        private protected RowList(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>All its rows. Whoever shows it changes them as he likes, and sees to the numbers below.</summary>
        public List<ListRow> Rows { get; } = new List<ListRow>();

        /// <summary>The number of the row that is chosen, from 0; below 0 for none.</summary>
        public int Chosen { get; set; } = -1;

        /// <summary>The number of the uppermost row that is shown, from 0.</summary>
        public int Top { get; set; }

        /// <summary>The colour of its text; null for the colours of the font.</summary>
        public Vector4? TextColor { get; set; }

        /// <summary>What lies under the row that is chosen.</summary>
        public Vector4 ChosenColor { get; set; } = new Vector4(0f, 96f, 111f, 255f) / byte.MaxValue;

        /// <summary>
        /// Asked when the player chooses a row, which is in <see cref="Chosen"/> then. With some keys it can be the one
        /// that was chosen before.
        /// </summary>
        public Action HasChosen { get; set; }
    }

    /// <summary>
    /// A list whose rows are chosen by pointing at them, and started by a click. The chosen row only stands out while
    /// the player points at the list or it has the keys.
    /// </summary>
    public sealed class PickList : RowList
    {
        public PickList(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>
        /// How wide its first columns are, three at most. The one after them has what is left. Empty when there is only
        /// one, as wide as the list.
        /// </summary>
        public int[] Columns { get; set; } = Array.Empty<int>();

        /// <summary>
        /// Asked when the player starts the chosen row, with a click or a key. With the key it can be a dim one.
        /// </summary>
        public Action Started { get; set; }
    }

    /// <summary>A list of one column whose rows are chosen by a click. The chosen row always stands out.</summary>
    public sealed class ListBox : RowList
    {
        public ListBox(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>What stands above it when it has a frame; empty for nothing.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The path of the picture of its frame, one of 64 by 64; null for no frame.</summary>
        public string Frame { get; set; }

        /// <summary>
        /// How high a row is; 0 for as high as the font. The text of a row stands in its middle, also when it is higher
        /// than the row and reaches beyond it.
        /// </summary>
        public int RowHeight { get; set; }

        /// <summary>
        /// The number of the row that the player pointed at in the last <see cref="IControlBoard.Frame"/>, a dim one
        /// too; below 0 for none.
        /// </summary>
        public int PointedAt { get; set; } = -1;
    }
}
