using System;
using Overdue.Shops;

namespace Overdue.Screens
{
    /// <summary>
    /// Which ten lines of a side's list are in its rows, and how the player goes through it. The selected line can lie
    /// outside of the ten after a trade.
    /// </summary>
    internal sealed class SideList
    {
        public const int ROWS = 10;

        // One of the old ten stays in sight.
        private const int TURN = ROWS - 1;

        private readonly IShopSide side;
        private readonly Action selectedAnother;

        /// <param name="selectedAnother">Asked whenever the player has got to another line.</param>
        public SideList(IShopSide side, Action selectedAnother)
        {
            this.side = side;
            this.selectedAnother = selectedAnother;
        }

        /// <summary>The number of the line in the uppermost row.</summary>
        public int First { get; private set; }

        /// <summary>The selected line; null without lines.</summary>
        public ShopLine Selected => At(side.Selected);

        public bool HasLinesAbove => First > 0;

        public bool HasLinesBelow => First < LastFirst;

        private int Count => side.Lines.Count;

        // What is in the uppermost row when the list is as far down as it goes.
        private int LastFirst => Math.Max(0, Count - ROWS);

        /// <summary>The line in a row; null when the row is empty.</summary>
        public ShopLine In(int row) => At(First + row);

        public bool IsSelected(int row) => First + row == side.Selected;

        /// <summary>Selects the line in a row.</summary>
        public void GoToRow(int row) => Select(First + row);

        public void GoDown()
        {
            int next = side.Selected + 1;
            if (next >= Count)
            {
                return;
            }

            if (next >= First + ROWS)
            {
                First = FirstBelow();
            }

            Select(next);
        }

        public void GoUp()
        {
            int next = side.Selected - 1;
            if (next < 0)
            {
                return;
            }

            if (next < First)
            {
                First = FirstAbove();
            }

            // It turns once at most, which is not always enough.
            Select(Math.Max(next, First));
        }

        /// <summary>To the lowest line in sight, and from there on.</summary>
        public void GoDownAPage()
        {
            int lowest = Math.Min(First + ROWS, Count) - 1;
            if (side.Selected != lowest)
            {
                Select(lowest);
            }
            else if (HasLinesBelow)
            {
                TurnOn();
            }
        }

        /// <summary>To the uppermost line in sight, and from there back.</summary>
        public void GoUpAPage()
        {
            if (side.Selected != First)
            {
                Select(First);
            }
            else
            {
                TurnBack();
            }
        }

        public void GoToFirst()
        {
            First = 0;
            Select(0);
        }

        public void GoToLast()
        {
            First = LastFirst;
            Select(Count - 1);
        }

        /// <summary>Turns the list on, and the selected line goes along, so that the mark stays in its row.</summary>
        public void TurnOn() => TurnTo(FirstBelow());

        /// <summary>Turns the list back in the same way.</summary>
        public void TurnBack() => TurnTo(FirstAbove());

        /// <summary>
        /// The list has other lines after a trade. It stays where it was, unless it is short or nothing would be in
        /// sight.
        /// </summary>
        public void Settle()
        {
            if (Count < ROWS || First >= Count)
            {
                First = LastFirst;
            }
        }

        private int FirstBelow() => Math.Min(First + TURN, LastFirst);

        private int FirstAbove() => Math.Max(First - TURN, 0);

        private void TurnTo(int first)
        {
            int moved = first - First;
            First = first;
            Select(Math.Max(0, Math.Min(side.Selected + moved, Count - 1)));
        }

        private void Select(int line)
        {
            int before = side.Selected;
            side.Selected = line;
            if (side.Selected != before)
            {
                selectedAnother();
            }
        }

        private ShopLine At(int line) => line >= 0 && line < Count ? side.Lines[line] : null;
    }
}
