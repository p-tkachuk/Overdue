using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// Which of the columns on the page of the games is chosen, by the pointer, by the keys or from outside, and where
    /// the keys lead from one to the next.
    /// </summary>
    internal sealed class GamesColumns
    {
        private const string TAB = "TAB", LEFT = "LEFTARROW", RIGHT = "RIGHTARROW";

        private readonly GamesColumn[] columns;
        private IControlBoard board;

        // Whether a key has led out of the page at its left since the last frame.
        private bool isLeftBackwards;

        /// <param name="columns">In the order in which the keys lead through them.</param>
        public GamesColumns(params GamesColumn[] columns)
        {
            this.columns = columns;
        }

        /// <summary>The one that is chosen; null for none.</summary>
        public GamesColumn Chosen { get; private set; }

        public Control First => EntryOf(columns);

        public Control Last => EntryOf(columns.Reverse());

        /// <summary>Puts all controls on the board, with no column chosen.</summary>
        public void Show(IControlBoard to)
        {
            board = to;
            isLeftBackwards = false;
            Chosen = null;
            foreach (GamesColumn column in columns)
            {
                column.Choose(false);
                RefreshHelp(column);
                board.Add(column.Cover);
                foreach (Control control in column.Controls)
                {
                    board.Add(control);
                }
            }
        }

        public void Hide()
        {
            foreach (Control control in columns.SelectMany(column => column.Controls.Append(column.Cover)))
            {
                board.Remove(control);
            }
        }

        /// <summary>Goes by who has the keys, or else by what the player points at.</summary>
        public void Frame()
        {
            GamesColumn withKeys = Array.Find(columns, column => column.Has(board.WithKeys));
            if (isLeftBackwards && withKeys == null)
            {
                Choose(null);
            }

            isLeftBackwards = false;
            if (withKeys != null && withKeys != Chosen)
            {
                Choose(withKeys);
            }
            else
            {
                Control at = board.PointedAt;
                Choose(Array.Find(columns, column => column.Cover == at && !column.IsDim) ?? Chosen);
            }

            Array.ForEach(columns, RefreshHelp);
        }

        /// <param name="column">Null for none.</param>
        public void Choose(GamesColumn column)
        {
            GamesColumn before = Chosen;
            if (column == before)
            {
                return;
            }

            Chosen = column;
            before?.Choose(false);
            column?.Choose(true);
            if (before != null && before.Has(board.WithKeys))
            {
                board.WithKeys = null;
            }
        }

        /// <summary>Chooses a column and gives one of its controls the keys.</summary>
        public void GoTo(GamesColumn column, Control control)
        {
            Choose(column);
            board.GoTo(control);
        }

        /// <returns>Whether the key is used up. Else it leads out of the page, or is none of its own.</returns>
        public bool Press(string key, HeldKeys held)
        {
            int from = Array.FindIndex(columns, column => column.Has(board.WithKeys));
            if (from < 0 || (key != TAB && key != LEFT && key != RIGHT))
            {
                return false;
            }

            bool isBack = key == LEFT || (key == TAB && (held & HeldKeys.Shift) != 0);
            IEnumerable<GamesColumn> others = isBack ? columns.Take(from).Reverse() : columns.Skip(from + 1);
            GamesColumn next = others.FirstOrDefault(column => !column.IsDim && column.Entry != null);
            if (next != null)
            {
                GoTo(next, next.Entry);
                return true;
            }

            if (key == LEFT && from == 0)
            {
                return true;
            }

            isLeftBackwards = isBack;
            return false;
        }

        private static Control EntryOf(IEnumerable<GamesColumn> columns) =>
            columns.Where(column => !column.IsDim).Select(column => column.EntryFromOutside)
                .FirstOrDefault(control => control != null);

        private static void RefreshHelp(GamesColumn column) => column.Cover.Help = column.WhyNot;
    }
}
