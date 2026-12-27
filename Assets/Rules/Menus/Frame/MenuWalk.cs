using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// Where Tab and the arrow keys lead in an open menu: along the ways of its controls, and where these end, from
    /// the bars to the page, from there to the users, and back to the bars.
    /// </summary>
    internal sealed class MenuWalk
    {
        private const string TAB = "TAB", LEFT = "LEFTARROW", RIGHT = "RIGHTARROW", UP = "UPARROW", DOWN = "DOWNARROW";

        private readonly IControlBoard board;
        private readonly IMenuPanel users;
        private readonly MenuBars bars;
        private readonly MenuPages pages;
        private Control last;

        /// <param name="users">Null for the menu that has none.</param>
        public MenuWalk(IControlBoard board, IMenuPanel users, MenuBars bars, MenuPages pages)
        {
            this.board = board;
            this.users = users;
            this.bars = bars;
            this.pages = pages;
        }

        /// <summary>
        /// Whether a key has led out of a panel since the last frame. The control that it led to may still be covered,
        /// so that the pointer seems to be on another one.
        /// </summary>
        public bool HasLedOut { get; private set; }

        /// <summary>
        /// Remembers which control has the keys now. Asked wherever somebody may have given or taken them.
        /// </summary>
        public void Remember() => last = board.WithKeys ?? last;

        /// <summary>The frame is over.</summary>
        public void EndFrame() => HasLedOut = false;

        /// <summary>Goes where a key leads while a page is shown; nowhere for another key.</summary>
        public void Go(string key, HeldKeys held)
        {
            if (key != TAB && key != LEFT && key != RIGHT && key != UP && key != DOWN)
            {
                return;
            }

            // Without the keys it goes on from the control that had them last, which may be gone by now.
            Control lent = null;
            if (board.WithKeys == null)
            {
                board.WithKeys = last;
                lent = board.WithKeys;
            }

            if (!board.Walk(key, held))
            {
                LeadOut(key, held);
            }

            if (lent != null && board.WithKeys == lent)
            {
                board.WithKeys = null;
            }
        }

        private void LeadOut(string key, HeldKeys held)
        {
            Control from = board.WithKeys;
            Control to = from == null ? null : key switch
            {
                TAB => (held & HeldKeys.Shift) != 0 ? Before(from) : After(from),
                RIGHT => IsOfMainPage(from) ? After(from) : null,
                LEFT => IsOfMainPage(from) ? Before(from) : null,
                _ => null,
            };
            if (to != null)
            {
                HasLedOut = true;
                board.GoTo(to);
            }
        }

        private Control After(Control from)
        {
            if (bars.Has(from))
            {
                return pages.Shown.First;
            }

            return users == null || IsOfUsers(from) ? pages.NextBar : users.First;
        }

        private Control Before(Control from)
        {
            if (bars.Has(from))
            {
                return users == null ? pages.Shown.Last : users.Last;
            }

            return users != null && from == users.First ? pages.Shown.Last : pages.NextBar;
        }

        private bool IsOfMainPage(Control control) => users != null && !bars.Has(control) && !IsOfUsers(control);

        private bool IsOfUsers(Control control)
        {
            Control first = users?.First;
            return first != null && (control == first || control.Ways?.Before == first);
        }
    }
}
