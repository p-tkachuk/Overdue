using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board of buttons and fields that does what the real one does: pointing, clicking, Enter, letters and the ways.
    /// A click is one frame with the button of the mouse down after one with it up.
    /// </summary>
    internal sealed class MenuBoard : IControlBoard
    {
        private const string FIELDS_KEY = "a";

        private readonly Pointer pointer;
        private readonly MenuPainter painter;
        private Control withKeys;
        private bool wasDown;

        public MenuBoard(Pointer pointer, MenuPainter painter)
        {
            this.pointer = pointer;
            this.painter = painter;
        }

        public List<Control> Controls { get; } = new List<Control>();

        /// <summary>What <see cref="Frame"/> was asked with, each time.</summary>
        public List<bool> Frames { get; } = new List<bool>();

        public string Typed { get; private set; } = string.Empty;

        public BarLook Bars { get; set; }

        public Control PointedAt { get; private set; }

        public Control WithKeys
        {
            get => withKeys;
            set => withKeys = CanHaveKeys(value) ? value : null;
        }

        public PushButton Button(string text) => Controls.OfType<PushButton>().Single(button => button.Text == text);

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
            (withKeys, PointedAt) = (null, null);
        }

        public void Frame(bool isPointers)
        {
            Frames.Add(isPointers);
            bool isClick = pointer.Buttons != 0 && !wasDown;
            wasDown = pointer.Buttons != 0;
            PointedAt = isPointers ? Controls.FirstOrDefault(CanBePointedAt) : null;
            if (isPointers && isClick)
            {
                WithKeys = PointedAt;
                (PointedAt as PushButton)?.Clicked?.Invoke();
            }
        }

        public bool Offer(string key, HeldKeys held)
        {
            if (withKeys is PushButton button && key == "ENTER")
            {
                button.Clicked?.Invoke();
                return true;
            }

            return withKeys is EditField && key == FIELDS_KEY;
        }

        public bool Walk(string key, HeldKeys held)
        {
            Control to = withKeys;
            do
            {
                to = Way(to?.Ways, key, held);
            }
            while (to != null && to.IsDim);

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
                pointer.Place = new Vector2(control.X + 5, control.Y + 5);
            }
        }

        public bool Type(char letter)
        {
            Typed += letter;
            return withKeys != null;
        }

        public void Paint(List<Cutout> to) => Controls.ForEach(control =>
        {
            string dim = control.IsDim ? " dim" : string.Empty;
            painter.Note(to, $"control {(control as PushButton)?.Text} {control.X},{control.Y}{dim}");
        });

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public void Write(TextBox box, string text) => throw new NotSupportedException();

        private static Control Way(Ways ways, string key, HeldKeys held) => key switch
        {
            "TAB" => held.HasFlag(HeldKeys.Shift) ? ways?.Before : ways?.Next,
            "LEFTARROW" => ways?.Left,
            "RIGHTARROW" => ways?.Right,
            "UPARROW" => ways?.Up,
            "DOWNARROW" => ways?.Down,
            _ => null,
        };

        private bool CanBePointedAt(Control control) => !control.IsDim && !control.IsHidden && Has(control);

        private bool Has(Control control) =>
            pointer.Place.X >= control.X && pointer.Place.X < control.X + control.Width
            && pointer.Place.Y >= control.Y && pointer.Place.Y < control.Y + control.Height;

        private bool CanHaveKeys(Control control) =>
            control != null && Controls.Contains(control) && !control.NeverHasKeys;
    }
}
