using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// Something that takes the place of the columns, in which the player changes several things. They count only when
    /// he accepts. This has what the three setups have in common: the three buttons at the foot, and what is asked.
    /// </summary>
    internal abstract class OptionSetup
    {
        /// <summary>Where the middle of the title is.</summary>
        protected const int TITLE_MIDDLE = 411;

        private const int TOP = 441, WIDTH = 96, HEIGHT = 16;
        private const int ACCEPT_LEFT = 265, CANCEL_LEFT = 362, DEFAULTS_LEFT = 459;

        private readonly PushButton accept;
        private readonly PushButton cancel;
        private readonly PushButton defaults;
        private readonly Action close;
        private Control[] own;

        /// <param name="close">Closes the setup.</param>
        protected OptionSetup(OptionTools tools, OptionQuestions questions, Action close)
        {
            Tools = tools;
            Questions = questions;
            this.close = close;
            accept = MakeBar(
                ACCEPT_LEFT, "Accept", "AcceptSettingsHelp", () => Desk.Ask(Questions.Accept(Accept, close)));
            cancel = MakeBar(CANCEL_LEFT, "Cancel", "CancelSettingsHelp", Cancel);
            defaults = MakeBar(
                DEFAULTS_LEFT, "Defaults", "LoadDefaultSettings", () => Desk.Ask(Questions.Reload(GoToStart)));
        }

        /// <summary>Whether anything is not as it was when the setup opened.</summary>
        public abstract bool HasChange { get; }

        /// <summary>The control that gets the keys as it opens.</summary>
        public Control First => own[0];

        public Control Last => defaults;

        /// <summary>How high the head is, behind the title.</summary>
        public virtual int HeadHeight => Tools.UsualHead;

        public OptionQuestions Questions { get; }

        protected OptionTools Tools { get; }

        /// <summary>That of the menu in which it is open.</summary>
        protected IMenuDesk Desk { get; private set; }

        private IEnumerable<Control> All => own.Append(accept).Append(cancel).Append(defaults);

        /// <summary>Takes everything as it is now, and puts the controls on the board.</summary>
        public void Open(IMenuDesk desk)
        {
            Desk = desk;
            Read();
            accept.IsDim = true;
            foreach (Control control in All)
            {
                desk.Board.Add(control);
            }
        }

        /// <summary>Takes the controls away. What has not been accepted is lost.</summary>
        public void Hide()
        {
            foreach (Control control in All)
            {
                Desk.Board.Remove(control);
            }
        }

        /// <param name="control">Null for none.</param>
        public bool Has(Control control) => All.Contains(control);

        /// <param name="pointedAt">
        /// The control of the page that the player points at; null for nothing, and for one that is not the page's.
        /// </param>
        public virtual void Frame(Control pointedAt) => accept.IsDim = !HasChange;

        /// <summary>Closes without writing anything, and asks before when he would lose something.</summary>
        public void Cancel()
        {
            if (HasChange)
            {
                Desk.Ask(Questions.Abort(close));
            }
            else
            {
                close();
            }
        }

        /// <summary>
        /// Whether the arrow keys to the sides do nothing in a control. They would lead out of the page from it.
        /// </summary>
        /// <param name="control">Null for none.</param>
        public bool HoldsSides(Control control) => own.Contains(control);

        public abstract void PaintUnder(List<Cutout> to);

        /// <summary>Adds what lies over the controls.</summary>
        public virtual void PaintOver(List<Cutout> to)
        {
        }

        /// <summary>Says which controls there are beside the three buttons. Asked once, as it is made.</summary>
        /// <param name="before">Where Tab with Shift leads from the first of the buttons.</param>
        /// <param name="controls">The first gets the keys as the setup opens.</param>
        protected void Lay(Control before, params Control[] controls)
        {
            own = controls;
            accept.Ways = new Ways { Next = cancel, Before = before, Left = defaults, Right = cancel };
            cancel.Ways = new Ways { Next = defaults, Before = accept, Left = accept, Right = defaults };
            defaults.Ways = new Ways { Next = First, Before = cancel, Left = cancel, Right = accept };
        }

        /// <summary>The ways of a control that has none to the sides.</summary>
        /// <param name="next">Where Tab leads; null for the first of the three buttons.</param>
        /// <param name="before">The same with Shift; null for the last of them.</param>
        protected Ways MakeWays(Control next, Control before, Control up = null, Control down = null) =>
            new Ways { Next = next ?? accept, Before = before ?? defaults, Up = up, Down = down };

        /// <summary>Takes everything as it is now.</summary>
        protected abstract void Read();

        /// <summary>Has everything be as the player wants it.</summary>
        protected abstract void Write();

        /// <summary>Changes everything to what the game has at first. It has to be accepted too.</summary>
        protected abstract void GoToStart();

        private void Accept()
        {
            Write();
            close();
        }

        private PushButton MakeBar(int x, string text, string help, Action clicked)
        {
            var bar = new PushButton(x, TOP)
            {
                Width = WIDTH, Height = HEIGHT, Font = OptionTools.BAR_FONT, Text = Tools.Text(text),
                Help = Tools.Text(help), Picture = OptionTools.PathOf("fs_bar"),
                BrightPicture = OptionTools.PathOf("fs_barmo"), PressedPicture = OptionTools.PathOf("fs_barhi"),
                DimPicture = OptionTools.PathOf("fs_bardk"),
            };

            // One that has got dim can still have the keys, and is clicked with them.
            bar.Clicked = () =>
            {
                if (!bar.IsDim)
                {
                    Tools.Okay();
                    clicked();
                }
            };
            return bar;
        }
    }
}
