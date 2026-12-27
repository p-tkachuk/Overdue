using System;
using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// The way from page to page in an open menu, and out of it: asks the page that is left, has the bars ride, and
    /// shows the page whose bar has arrived.
    /// </summary>
    internal sealed class MenuPages
    {
        private const string CHOSEN = "select_yes";

        private readonly MenuKind kind;
        private readonly MenuTools tools;
        private readonly MenuBars bars;
        private readonly Action<Action> close;

        // The page that is shown, or whose bar rides.
        private int page;
        private bool isShown;
        private int item;
        private BarRide ride;

        // What comes when the bar that rides back has arrived.
        private Action next;

        /// <param name="close">Closes the menu, and then does what it is given; null for nothing.</param>
        /// <param name="openOther">Opens the other menu, when this one is closed.</param>
        public MenuPages(MenuKind kind, MenuTools tools, MenuBars bars, Action<Action> close, Action openOther)
        {
            this.kind = kind;
            this.tools = tools;
            this.bars = bars;
            this.close = close;
            bars.Other.Clicked = () => Click(bars.Other, () => Leave(true, () => close(openOther)));
            bars.Exit.Clicked = () => Click(bars.Exit, GoOut);
            for (int index = 0; index < bars.Pages.Count; index++)
            {
                int to = index;
                bars.Pages[to].Clicked = () => Click(bars.Pages[to], () => GoTo(to));
            }
        }

        /// <summary>The page that is shown; null while a bar rides.</summary>
        public IMenuPage Shown => isShown ? kind.Pages[page] : null;

        /// <summary>The bar that gets the keys behind the controls of the page; null for none.</summary>
        public PushButton NextBar => bars.After(page);

        /// <summary>Whether the page that was shown last needs the place at the lower left.</summary>
        public bool HidesFoot { get; private set; }

        /// <summary>The bar of the first page rides out.</summary>
        /// <param name="wanted">Its number. If its bar is dim, it is the uppermost page.</param>
        /// <param name="wantedItem">What it gets as it is shown.</param>
        public void Begin(int wanted, int wantedItem)
        {
            item = wantedItem;
            RideOut(bars.Pages[wanted].IsDim ? 0 : wanted);
        }

        /// <summary>The player wants to go to the next page below or above that can be opened.</summary>
        public void Turn(bool isBelow)
        {
            int beside = bars.PageBeside(page, isBelow);
            if (beside >= 0)
            {
                GoTo(beside);
            }
        }

        /// <summary>The player wants to go out of the menu.</summary>
        public void GoOut()
        {
            if (!bars.Exit.IsDim)
            {
                Leave(true, () => close(null));
            }
        }

        /// <summary>Goes out without asking the page.</summary>
        /// <param name="then">What comes when the menu is closed; null for nothing.</param>
        public void Close(Action then)
        {
            if (isShown)
            {
                HideAndRideBack(() => close(then));
            }
            else if (ride != null && ride.IsBack)
            {
                next = () => close(then);
            }
            else
            {
                close(then);
            }
        }

        /// <summary>One frame of the bar that rides, if there is one.</summary>
        public void Ride(float seconds)
        {
            if (isShown || !ride.Ride(seconds))
            {
                return;
            }

            if (ride.IsBack)
            {
                next();
            }
            else
            {
                Show();
            }
        }

        /// <summary>The menu closes: hides the page if it is shown.</summary>
        public void Hide()
        {
            if (isShown)
            {
                isShown = false;
                kind.Pages[page].Hide();
            }
        }

        public void PaintWay(List<Cutout> to) => ride.Paint(to);

        private void Click(PushButton bar, Action go)
        {
            if (isShown && !bar.IsDim)
            {
                tools.Play(CHOSEN);
                go();
            }
        }

        private void GoTo(int to) => Leave(false, () => RideOut(to));

        private void Leave(bool closes, Action then)
        {
            IMenuPage left = Shown;

            // The page may keep the way out, and use it when it is shown no longer.
            void Go()
            {
                if (Shown == left)
                {
                    HideAndRideBack(then);
                }
            }

            if (left.MayLeave(closes, Go))
            {
                Go();
            }
        }

        private void HideAndRideBack(Action then)
        {
            next = then;
            ride.TurnBack();
            Hide();
        }

        private void RideOut(int to)
        {
            page = to;
            ride = new BarRide(tools, bars.Pages[to]);
        }

        private void Show()
        {
            isShown = true;
            bars.Show(page);
            IMenuPage shown = kind.Pages[page];
            int first = item;
            item = 0;
            shown.Show(first);
            HidesFoot = shown.HidesFoot;
            if (tools.Board.WithKeys != null && NextBar != null)
            {
                tools.Board.WithKeys = NextBar;
            }
        }
    }
}
