using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;

namespace Overdue.Battles
{
    /// <summary>Puts on the board what can be clicked now, and sees to what the pointer does there.</summary>
    internal sealed class ChoiceScreen
    {
        private readonly IControlBoard board;
        private readonly ChoiceState state;
        private readonly ChoiceUp upNow;
        private readonly ChoiceFlow flow;
        private readonly ChoiceButtons buttons;
        private readonly ChoiceWords words;
        private readonly Action takeRow;

        private IReadOnlyList<ChoiceButton> up = Array.Empty<ChoiceButton>();
        private ChoiceList list;

        // On which the pointer lies; null for none.
        private ChoiceButton pointed;

        // Whether a click has done anything in this frame.
        private bool isClicked;

        public ChoiceScreen(
            IControlBoard board, ChoiceState state, ChoiceUp upNow, ChoiceFlow flow, ChoiceButtons buttons,
            ChoiceWords words)
        {
            this.board = board;
            this.state = state;
            this.upNow = upNow;
            this.flow = flow;
            this.buttons = buttons;
            this.words = words;
            takeRow = TakeRow;
            foreach (ChoiceButton one in buttons.All)
            {
                one.Control.Clicked = () => Click(one);
            }
        }

        /// <summary>Nothing is up, and the player points at nothing.</summary>
        public void Clear()
        {
            board.Clear();
            up = Array.Empty<ChoiceButton>();
            list = null;
            pointed = null;
        }

        /// <summary>The board without anything, as it has to know which button of the mouse is down.</summary>
        public void Rest()
        {
            if (up.Count > 0 || list != null)
            {
                Clear();
            }

            pointed = null;
            board.Frame(false);
        }

        /// <summary>One frame of a fight. The player clicks and points; what comes up by that is up at once.</summary>
        public void Frame(bool isPointers)
        {
            Put();
            ChoiceList before = list;
            isClicked = false;
            board.Frame(isPointers);
            if (isClicked)
            {
                Put();
            }

            Point(up.FirstOrDefault(one => one.Control == board.PointedAt));
            if (list != null && list == before)
            {
                state.Rows.Point(state.Asked, board.PointedAt == list.Box ? list.Box.PointedAt : (int?)null);
            }
        }

        private void Put()
        {
            IReadOnlyList<ChoiceButton> buttonsNow = buttons.Up();
            ChoiceList listNow = upNow.List;
            foreach (ChoiceButton one in up.Except(buttonsNow))
            {
                board.Remove(one.Control);
            }

            if (list != null && list != listNow)
            {
                board.Remove(list.Box);
            }

            foreach (ChoiceButton one in buttonsNow)
            {
                board.Add(one.Control);
            }

            if (listNow != null)
            {
                if (listNow != list)
                {
                    listNow.ScrollUp();
                }

                state.Rows.Follow(state.Asked);
                listNow.Box.X = buttons.Left;
                listNow.Box.HasChosen = takeRow;
                board.Add(listNow.Box);
            }

            up = buttonsNow;
            list = listNow;
        }

        // While the pointer stays where it is nothing happens, so that a key can aim elsewhere.
        private void Point(ChoiceButton at)
        {
            if (at == pointed)
            {
                return;
            }

            words.Hide();
            pointed = at;
            if (at != null)
            {
                words.Say("UndefinedHotButton");
                at.Pointed();
                words.Show();
            }
        }

        private void Click(ChoiceButton one)
        {
            isClicked = true;
            Point(one);
            one.Clicked();
            words.Hide();
        }

        // As with a button, that the pointer has come there counts before the click.
        private void TakeRow()
        {
            isClicked = true;
            Point(null);
            state.Rows.Point(state.Asked, list.Box.Chosen);
            flow.TakeRow(list.Box.Chosen, false);
        }
    }
}
