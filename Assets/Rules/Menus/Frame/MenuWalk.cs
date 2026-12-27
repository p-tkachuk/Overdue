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

        /// <summary>The frame is over.</summary>
        public void EndFrame() => HasLedOut = false;

        /// <summary>
        /// Goes where a key leads while a page is shown; nowhere for another key, and while no control has the keys.
        /// </summary>
        public void Go(string key, HeldKeys held)
        {
            bool isWay = key == TAB || key == LEFT || key == RIGHT || key == UP || key == DOWN;
            if (isWay && board.WithKeys != null && !board.Walk(key, held))
            {
                LeadOut(key, held);
            }
        }

        /// <summary>Goes from the page to the next bar, whoever has the keys.</summary>
        /// <returns>False when there is none.</returns>
        public bool GoToNextBar() => GoTo(pages.NextBar);

        private void LeadOut(string key, HeldKeys held)
        {
            Control from = board.WithKeys;
            GoTo(key switch
            {
                TAB => (held & HeldKeys.Shift) != 0 ? Before(from) : After(from),
                RIGHT => IsOfMainPage(from) ? After(from) : null,
                LEFT => IsOfMainPage(from) ? Before(from) : null,
                _ => null,
            });
        }

        private bool GoTo(Control to)
        {
            if (to == null)
            {
                return false;
            }

            HasLedOut = true;
            board.GoTo(to);
            return true;
        }

        private Control AfterPage => users == null ? pages.NextBar : users.First;

        private Control After(Control from)
        {
            if (bars.Has(from))
            {
                return pages.Shown.First ?? (pages.Shown.LetsPass ? AfterPage : null);
            }

            return IsOfUsers(from) ? pages.NextBar : AfterPage;
        }

        private Control Before(Control from)
        {
            bool isAtPage = users == null ? bars.Has(from) : from == users.First;
            if (isAtPage)
            {
                return pages.Shown.Last ?? (pages.Shown.LetsPass ? pages.NextBar : null);
            }

            return bars.Has(from) ? users.Last : pages.NextBar;
        }

        private bool IsOfMainPage(Control control) => users != null && !bars.Has(control) && !IsOfUsers(control);

        private bool IsOfUsers(Control control)
        {
            Control first = users?.First;
            return first != null && (control == first || control.Ways?.Before == first);
        }
    }
}
