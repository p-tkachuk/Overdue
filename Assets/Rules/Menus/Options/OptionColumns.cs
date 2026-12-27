using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// The three columns side by side: which one is chosen, by the pointer or by the keys, and how the keys lead from
    /// one to the next. A setup can take their place.
    /// </summary>
    internal sealed class OptionColumns
    {
        private readonly OptionGameColumn game;
        private readonly OptionAudioColumn audio;
        private readonly OptionColumn[] all;
        private readonly OptionWays ways;
        private IControlBoard board;
        private OptionColumn chosen;

        // Whether none can be chosen, as a setup is there.
        private bool isBack;

        // Whether a key has led out of the page at its front since the last frame.
        private bool isLeftBackwards;

        public OptionColumns(OptionGameColumn game, OptionVideoColumn video, OptionAudioColumn audio)
        {
            this.game = game;
            this.audio = audio;
            all = new OptionColumn[] { game, video, audio };
            ways = new OptionWays(game, video, audio);
        }

        /// <summary>Where the keys come in from outside.</summary>
        public Control First => game.Keys;

        public Control Last => audio.Master;

        /// <summary>Has all sliders go to the settings.</summary>
        public void Read() => Array.ForEach(all, column => column.Read());

        /// <summary>Puts all controls on a board.</summary>
        /// <param name="column">Which column is chosen then, from 1; none for any other number.</param>
        public void Show(IControlBoard to, int column)
        {
            (board, chosen, isLeftBackwards) = (to, null, false);
            foreach (OptionColumn one in all)
            {
                one.Choose(false);
                one.Release();
                one.Refresh();
            }

            foreach (Control control in all.SelectMany(one => one.Controls))
            {
                board.Add(control);
            }

            // They lie under the controls.
            foreach (OptionColumn one in all)
            {
                board.Add(one.Cover);
            }

            Choose(all.ElementAtOrDefault(column - 1));
        }

        public void Hide()
        {
            foreach (Control control in all.SelectMany(column => column.Controls.Append(column.Cover)))
            {
                board.Remove(control);
            }
        }

        /// <summary>A setup takes their place, or no longer does. In both cases none is chosen.</summary>
        public void StandBack(bool isBehind)
        {
            Choose(null);
            isBack = isBehind;
            Array.ForEach(all, column => column.StandBack(isBehind));
        }

        /// <summary>Whether a control is one of theirs, the invisible buttons too.</summary>
        /// <param name="control">Null for none.</param>
        public bool Has(Control control) =>
            Of(control) != null || (control != null && Array.Exists(all, column => column.Cover == control));

        /// <summary>Goes by who has the keys, or else by what the player points at.</summary>
        public void Frame()
        {
            Array.ForEach(all, column => column.Refresh());
            bool isLeft = isLeftBackwards;
            isLeftBackwards = false;
            if (isBack)
            {
                return;
            }

            OptionColumn withKeys = Of(board.WithKeys);
            if (isLeft && withKeys == null)
            {
                Choose(null);
            }

            if (withKeys != null && withKeys != chosen)
            {
                Choose(withKeys);
            }
            else
            {
                Choose(Array.Find(all, column => column.Cover == board.PointedAt) ?? chosen);
            }
        }

        /// <summary>Chooses the column of a control and gives that the keys. The pointer goes along.</summary>
        public void GoTo(Control control)
        {
            Choose(Of(control));
            board.GoTo(control);
        }

        /// <returns>Whether the key is used up. Else it leads out of the page, or is none of its own.</returns>
        public bool Press(string key, HeldKeys held)
        {
            Control from = board.WithKeys;
            if (!ways.IsWay(from, key))
            {
                return false;
            }

            bool isShift = (held & HeldKeys.Shift) != 0;
            Control to = ways.To(from, key, isShift);
            if (to == null)
            {
                isLeftBackwards = isShift;
                return false;
            }

            GoTo(to);
            return true;
        }

        /// <param name="hasPictures">Whether the player wants more than plain pictures.</param>
        public void Paint(List<Cutout> to, bool hasPictures)
        {
            Array.ForEach(all, column => column.PaintFrame(to, hasPictures));
            Array.ForEach(all, column => column.PaintName(to));
        }

        /// <summary>Adds what is told of the chosen column below all three.</summary>
        public void PaintSheet(List<Cutout> to) => chosen?.PaintSheet(to, board.PointedAt);

        public void PaintCaptions(List<Cutout> to) => chosen?.PaintCaptions(to);

        private OptionColumn Of(Control control) =>
            control == null ? null : Array.Find(all, column => column.Controls.Contains(control));

        // Null for none. What is in the one before loses the keys.
        private void Choose(OptionColumn column)
        {
            OptionColumn before = chosen;
            if (column == before)
            {
                return;
            }

            chosen = column;
            before?.Choose(false);
            column?.Choose(true);
            if (before != null && Of(board.WithKeys) == before)
            {
                board.WithKeys = null;
            }
        }
    }
}
