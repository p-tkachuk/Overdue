using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board that only holds the controls and says who has the keys. A test sets what the player points at. As with
    /// the real one a hidden control loses the keys with the next frame.
    /// </summary>
    internal sealed class OptionBoard : IControlBoard
    {
        private readonly Action<Vector2> movePointer;
        private Control withKeys;

        public OptionBoard(Action<Vector2> movePointer)
        {
            this.movePointer = movePointer;
        }

        public List<Control> Controls { get; } = new List<Control>();

        public BarLook Bars { get; set; }

        public Control PointedAt { get; set; }

        public Control WithKeys
        {
            get => withKeys;
            set => withKeys = CanHaveKeys(value) ? value : null;
        }

        public void Add(Control control)
        {
            if (!Controls.Contains(control))
            {
                Controls.Add(control);
            }
        }

        public void Remove(Control control)
        {
            Controls.Remove(control);
            if (withKeys == control)
            {
                withKeys = null;
            }
        }

        public void Clear()
        {
            Controls.Clear();
            withKeys = null;
        }

        public void Frame(bool isPointers)
        {
            if (withKeys != null && withKeys.IsHidden)
            {
                withKeys = null;
            }
        }

        public bool Walk(string key, HeldKeys held)
        {
            Control to = withKeys;
            do
            {
                to = Way(to, key, held);
            }
            while (to != null && (to.IsDim || to.IsHidden));

            if (to == null || to == withKeys)
            {
                return false;
            }

            GoTo(to);
            return true;
        }

        public void GoTo(Control control)
        {
            if (CanHaveKeys(control))
            {
                WithKeys = control;
                movePointer(new Vector2(control.X + 5, control.Y + 5));
            }
        }

        public void Write(TextBox box, string text) => throw new NotSupportedException();

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Offer(string key, HeldKeys held) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();

        private static Control Way(Control from, string key, HeldKeys held)
        {
            Ways ways = from?.Ways;
            return key switch
            {
                "TAB" => held.HasFlag(HeldKeys.Shift) ? ways?.Before : ways?.Next,
                "LEFTARROW" => ways?.Left,
                "RIGHTARROW" => ways?.Right,
                "UPARROW" => ways?.Up,
                "DOWNARROW" => ways?.Down,
                _ => null,
            };
        }

        private bool CanHaveKeys(Control control) =>
            control != null && Controls.Contains(control) && !control.IsHidden && !control.NeverHasKeys;
    }
}
