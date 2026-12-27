using System;
using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board that only holds the controls and says who has the keys. A test sets what the player points at. As with
    /// the real one a hidden control loses the keys with the next frame.
    /// </summary>
    internal sealed class ModBoard : IControlBoard
    {
        private Control withKeys;

        /// <summary>The control to which somebody went last, and the pointer with him; null for none.</summary>
        public Control GoneTo { get; private set; }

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

        public bool Walk(string key, HeldKeys held) => throw new NotSupportedException();

        public void GoTo(Control control)
        {
            if (CanHaveKeys(control))
            {
                WithKeys = GoneTo = control;
            }
        }

        public void Write(TextBox box, string text) => throw new NotSupportedException();

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Offer(string key, HeldKeys held) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();

        private bool CanHaveKeys(Control control) =>
            control != null && Controls.Contains(control) && !control.IsHidden && !control.NeverHasKeys;
    }
}
