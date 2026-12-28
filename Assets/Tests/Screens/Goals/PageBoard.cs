using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board that only holds the controls and says who has the keys. A test sets what the player points at. Each text
    /// that is written into a box is one line of it.
    /// </summary>
    internal sealed class PageBoard : IControlBoard
    {
        private Control withKeys;

        public List<Control> Controls { get; } = new List<Control>();

        public BarLook Bars { get; set; }

        public Control PointedAt { get; set; }

        public Control WithKeys
        {
            get => withKeys;
            set => withKeys = value != null && Controls.Contains(value) && !value.NeverHasKeys ? value : null;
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
            withKeys = withKeys == control ? null : withKeys;
            PointedAt = PointedAt == control ? null : PointedAt;
        }

        public void Clear()
        {
            Controls.Clear();
            withKeys = PointedAt = null;
        }

        public void Write(TextBox box, string text) => box.Lines.Add(text);

        /// <summary>The one control whose upper left corner is there.</summary>
        public Control At(int x, int y) => Controls.Single(one => one.X == x && one.Y == y);

        public void Frame(bool isPointers) => throw new NotSupportedException();

        public bool Walk(string key, HeldKeys held) => throw new NotSupportedException();

        public void GoTo(Control control) => throw new NotSupportedException();

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Offer(string key, HeldKeys held) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();
    }
}
