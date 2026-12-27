using System;

namespace Overdue.Painting
{
    /// <summary>
    /// Chooses and starts the rows of lists as the player wants it. What is asked then can change everything, so it
    /// always comes last.
    /// </summary>
    internal static class ListWorker
    {
        /// <summary>The pointer has come onto a row.</summary>
        /// <param name="row"><see cref="ScrolledRows.NONE"/> when it is on none.</param>
        public static void PointAt(PickList list, int row)
        {
            if (row != ScrolledRows.NONE && row != list.Chosen)
            {
                list.Chosen = row;
                list.HasChosen?.Invoke();
            }
        }

        /// <param name="row"><see cref="ScrolledRows.NONE"/> when the click is on none.</param>
        public static void Click(RowList list, int row)
        {
            if (row == ScrolledRows.NONE || list.Rows[row].IsDim)
            {
                return;
            }

            list.Chosen = row;
            (list is PickList pick ? pick.Started : list.HasChosen)?.Invoke();
        }

        /// <summary>A key goes down while the list has the keys.</summary>
        public static void Press(RowList list, in ScrolledRows rows, string key)
        {
            if (rows.Count == 0)
            {
                return;
            }

            int last = rows.Count - 1;
            int chosen = ChosenOf(list);
            switch (key)
            {
                case "UPARROW" when chosen > 0:
                case "MWHEELUP" when chosen > 0:
                    Choose(list, rows, chosen - 1);
                    break;
                case "DOWNARROW" when chosen < last:
                case "MWHEELDOWN" when chosen < last:
                    Choose(list, rows, chosen + 1);
                    break;
                case "PGUP":
                case "KP_PGUP":
                    Choose(list, rows, Math.Max(chosen - rows.Page, 0));
                    break;
                case "PGDN":
                case "KP_PGDN":
                    Choose(list, rows, Math.Clamp(chosen + rows.Page, 0, last));
                    break;
                case "HOME":
                    Choose(list, rows, 0);
                    break;
                case "END":
                    Choose(list, rows, last);
                    break;
                case "ENTER" when list.Chosen >= 0 && list.Chosen <= last:
                    (list as PickList)?.Started?.Invoke();
                    break;
            }
        }

        /// <summary>
        /// The player types a letter while the list has the keys: the next row that begins with it is chosen, round
        /// from the last to the first, and the first of all when none was.
        /// </summary>
        public static void Type(ListBox list, in ScrolledRows rows, char letter)
        {
            if (rows.Count == 0 || !IsLetterOrDigit(letter))
            {
                return;
            }

            int chosen = ChosenOf(list);
            Choose(list, rows, chosen < 0 ? 0 : NextWith(list, chosen, letter));
        }

        // The row itself when no other begins with the letter.
        private static int NextWith(ListBox list, int chosen, char letter)
        {
            for (int step = 1; step < list.Rows.Count; step++)
            {
                int row = (chosen + step) % list.Rows.Count;
                string[] cells = list.Rows[row].Cells;
                if (cells.Length > 0 && !string.IsNullOrEmpty(cells[0])
                    && char.ToUpperInvariant(cells[0][0]) == char.ToUpperInvariant(letter))
                {
                    return row;
                }
            }

            return chosen;
        }

        private static void Choose(RowList list, in ScrolledRows rows, int row)
        {
            list.Chosen = row;
            rows.Show(row);
            list.HasChosen?.Invoke();
        }

        // Below 0 for none. A number behind the last row, as when rows have been taken away, counts as the last one.
        private static int ChosenOf(RowList list) =>
            Math.Clamp(list.Chosen, ScrolledRows.NONE, list.Rows.Count - 1);

        private static bool IsLetterOrDigit(char letter) =>
            (letter >= 'a' && letter <= 'z') || (letter >= 'A' && letter <= 'Z') || (letter >= '0' && letter <= '9');
    }
}
