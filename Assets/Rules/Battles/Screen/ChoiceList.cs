using System.Collections.Generic;
using Overdue.Painting;

namespace Overdue.Battles
{
    /// <summary>
    /// One list as it can be up over a plaque, and what it remembers while it is not. One that is made anew is another
    /// one.
    /// </summary>
    internal sealed class ChoiceList
    {
        /// <summary>What <see cref="Known"/> is for no row.</summary>
        public const int NONE = -1;

        private const string FRAME = "graphics/interface/windows/battle_border2.tga";
        private const int WIDTH = 200;
        private const int ROW = 12;
        private const int EDGES = 12;

        // Where its rows would begin if it had none.
        private const int LOWEST = 391;

        /// <param name="title">As the player reads it.</param>
        public ChoiceList(string title, IEnumerable<ListRow> rows)
        {
            Box = new ListBox(0, 0) { Title = title, Frame = FRAME, NeverHasKeys = true, Width = WIDTH };
            Box.Rows.AddRange(rows);
            Box.Y = LOWEST - (ROW * Box.Rows.Count);
            Box.Height = (ROW * Box.Rows.Count) + EDGES;
        }

        public ListBox Box { get; }

        /// <summary>The row at which the player pointed last, from 0.</summary>
        public int Known { get; set; } = NONE;

        /// <summary>It begins with its first row again.</summary>
        public void ScrollUp() => Box.Top = 0;
    }
}
