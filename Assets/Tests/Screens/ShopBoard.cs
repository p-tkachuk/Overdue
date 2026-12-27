using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board on which the pointer finds the controls by their places, so that a test needs to know nothing of how the
    /// code keeps them. A click is asked as the button goes down, and gives the keys.
    /// </summary>
    internal sealed class ShopBoard : IControlBoard
    {
        private readonly Pointer pointer;
        private readonly ShopPainter painter;
        private Control withKeys;
        private bool wasDown;

        public ShopBoard(Pointer pointer, ShopPainter painter)
        {
            this.pointer = pointer;
            this.painter = painter;
        }

        public List<Control> Controls { get; } = new List<Control>();

        /// <summary>What <see cref="Frame"/> was told last; null before the first time.</summary>
        public bool? WasPointers { get; private set; }

        public BarLook Bars { get; set; }

        public Control PointedAt { get; private set; }

        public Control WithKeys
        {
            get => withKeys;
            set => withKeys = value != null && Controls.Contains(value) && !value.IsHidden && !value.NeverHasKeys
                ? value
                : null;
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
            withKeys = null;
            PointedAt = null;
        }

        public void Frame(bool isPointers)
        {
            WasPointers = isPointers;
            bool isDown = pointer.Buttons != 0;
            bool hasChanged = isDown != wasDown;
            wasDown = isDown;
            PointedAt = isPointers ? At((int)pointer.Place.X, (int)pointer.Place.Y) : null;
            if (!isPointers || !hasChanged)
            {
                return;
            }

            if (!isDown)
            {
                (PointedAt as PushButton)?.Released?.Invoke();
                return;
            }

            WithKeys = PointedAt;
            (PointedAt as PushButton)?.Clicked?.Invoke();
        }

        /// <summary>The control that can be used at a place; null for none.</summary>
        public PushButton At(int x, int y) => (PushButton)Controls.Find(
            one => !one.IsDim && !one.IsHidden && Encloses(one, x, y));

        /// <summary>The control that has its upper left corner there, whether it can be used or not.</summary>
        public PushButton Corner(int x, int y) =>
            (PushButton)Controls.Find(one => !one.IsHidden && one.X == x && one.Y == y);

        public bool Offer(string key, HeldKeys held)
        {
            if (key != "ENTER" || !(withKeys is PushButton button))
            {
                return false;
            }

            button.Clicked?.Invoke();
            return true;
        }

        public void Paint(List<Cutout> to) => painter.Note(to, "controls");

        public bool Walk(string key, HeldKeys held) => throw new NotSupportedException();

        public void GoTo(Control control) => throw new NotSupportedException();

        public void Write(TextBox box, string text) => throw new NotSupportedException();

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        private static bool Encloses(Control control, int x, int y) =>
            x >= control.X && x < control.X + control.Width && y >= control.Y && y < control.Y + control.Height;
    }
}
