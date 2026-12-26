using System;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Scrolls boxes of text: never above the first line, nor so far that there is room left below the last one.
    /// </summary>
    internal static class Scrolling
    {
        /// <summary>How high all rows are together.</summary>
        public static int ShownHeight(this TextBox box) => box.Rows * box.LineHeight;

        /// <summary>The uppermost line when it has scrolled to the end.</summary>
        public static int LastTop(this TextBox box) => Math.Max(0, box.Lines.Count - box.Rows);

        /// <summary>How many lines a whole page is: one stays to be seen.</summary>
        public static int Page(this TextBox box) => Math.Max(0, box.Rows - 1);

        /// <param name="lines">Below 0 to go up.</param>
        public static void Scroll(this TextBox box, int lines) => box.ScrollTo(box.Top + lines);

        /// <param name="line">The one that is to be the uppermost.</param>
        public static void ScrollTo(this TextBox box, int line) => box.Top = Math.Clamp(line, 0, box.LastTop());

        /// <summary>A key goes down while the box has the keys.</summary>
        public static void Press(this TextBox box, string key)
        {
            switch (key)
            {
                case "UPARROW":
                case "MWHEELUP":
                    box.Scroll(-1);
                    break;
                case "DOWNARROW":
                case "MWHEELDOWN":
                    box.Scroll(1);
                    break;
                case "PGUP":
                case "KP_PGUP":
                    box.Scroll(-box.Page());
                    break;
                case "PGDN":
                case "KP_PGDN":
                    box.Scroll(box.Page());
                    break;
                case "HOME":
                    box.ScrollTo(0);
                    break;
                case "END":
                    box.ScrollTo(box.LastTop());
                    break;
            }
        }
    }
}
