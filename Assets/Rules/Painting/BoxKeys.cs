namespace Overdue.Painting
{
    /// <summary>What keys do with a box of text, and the wheel with a list that it scrolls.</summary>
    internal static class BoxKeys
    {
        /// <summary>A key goes down while the box or the list has the keys.</summary>
        public static void Press(in ScrolledRows rows, string key)
        {
            switch (key)
            {
                case "UPARROW":
                case "MWHEELUP":
                    rows.Scroll(-1);
                    break;
                case "DOWNARROW":
                case "MWHEELDOWN":
                    rows.Scroll(1);
                    break;
                case "PGUP":
                case "KP_PGUP":
                    rows.Scroll(-rows.Page);
                    break;
                case "PGDN":
                case "KP_PGDN":
                    rows.Scroll(rows.Page);
                    break;
                case "HOME":
                    rows.ScrollTo(0);
                    break;
                case "END":
                    rows.ScrollTo(rows.LastTop);
                    break;
            }
        }
    }
}
