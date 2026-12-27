namespace Overdue.Painting
{
    /// <summary>
    /// How wide the columns of a pick list are: those that it names, and one more that has what is left of its width. A
    /// scroll bar takes its room from the widest of the named ones and from the last one alike.
    /// </summary>
    internal readonly struct ListColumns
    {
        // Null for none.
        private readonly int[] named;

        private readonly int last;
        private readonly int widest;
        private readonly int barWidth;

        /// <param name="barWidth">0 without a scroll bar.</param>
        public ListColumns(PickList list, int barWidth)
        {
            named = list.Columns;
            this.barWidth = barWidth;
            last = list.Width - barWidth;
            widest = 0;
            for (int column = 0; column < named?.Length; column++)
            {
                last -= named[column];
                widest = named[column] > named[widest] ? column : widest;
            }
        }

        public int Count => (named?.Length ?? 0) + 1;

        public int WidthOf(int column)
        {
            if (column == Count - 1)
            {
                return last;
            }

            return column == widest ? named[column] - barWidth : named[column];
        }
    }
}
