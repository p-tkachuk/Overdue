using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board that does what the real one does with buttons and pick lists: pointing, clicking, Enter and the ways.
    /// The first control lies over the others, and one has the pixels behind its right and lower sides too. A text is
    /// one line, whatever its length.
    /// </summary>
    internal sealed class KitBoard : IControlBoard
    {
        private const float INSIDE = 5f;
        private const int ROW_HEIGHT = 15;

        private readonly Pointer pointer;
        private Control withKeys;
        private bool wasDown;

        public KitBoard(Pointer pointer)
        {
            this.pointer = pointer;
        }

        public List<Control> Controls { get; } = new List<Control>();

        public IEnumerable<Control> There => Controls.Where(one => !one.IsHidden);

        public BarLook Bars { get; set; }

        public Control PointedAt { get; private set; }

        public Control WithKeys
        {
            get => withKeys?.IsHidden == true ? null : withKeys;
            set => withKeys = CanHaveKeys(value) ? value : null;
        }

        /// <summary>The one that is not hidden with its upper left corner there; null for none.</summary>
        public Control At(int x, int y) => There.SingleOrDefault(one => one.X == x && one.Y == y);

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
            bool isDown = (pointer.Buttons & 1) != 0, isNew = isDown && !wasDown;
            wasDown = isDown;
            PointedAt = isPointers ? There.FirstOrDefault(IsPointedAt) : null;
            if (PointedAt != null && isNew)
            {
                WithKeys = PointedAt;
                Click(PointedAt);
            }
        }

        public bool Offer(string key, HeldKeys held)
        {
            switch (WithKeys)
            {
                case PushButton button when key == "ENTER":
                    button.Clicked?.Invoke();
                    return true;
                case PickList list when key == "ENTER":
                    list.Started?.Invoke();
                    return true;
                case PickList _:
                    return key == "UPARROW" || key == "DOWNARROW";
                default:
                    return false;
            }
        }

        public bool Walk(string key, HeldKeys held)
        {
            var passed = new HashSet<Control>();
            Control at = WithKeys;
            while (at != null && passed.Add(at))
            {
                at = Way(at.Ways, key, held);
                if (at != null && !passed.Contains(at) && !at.IsDim && CanHaveKeys(at))
                {
                    GoTo(at);
                    return true;
                }
            }

            return false;
        }

        public void GoTo(Control control)
        {
            if (CanHaveKeys(control))
            {
                WithKeys = control;
                pointer.Place = new Vector2(control.X + INSIDE, control.Y + INSIDE);
            }
        }

        public void Write(TextBox box, string text) => box.Lines.Add(text);

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();

        private static Control Way(Ways ways, string key, HeldKeys held) => key switch
        {
            "TAB" => held.HasFlag(HeldKeys.Shift) ? ways?.Before : ways?.Next,
            "LEFTARROW" => ways?.Left,
            "RIGHTARROW" => ways?.Right,
            "UPARROW" => ways?.Up,
            "DOWNARROW" => ways?.Down,
            _ => null,
        };

        private void Click(Control control)
        {
            if (control is PushButton button)
            {
                button.Clicked?.Invoke();
            }
            else if (control is PickList list)
            {
                int row = list.Top + ((int)pointer.Place.Y - list.Y) / ROW_HEIGHT;
                if (row < list.Rows.Count && !list.Rows[row].IsDim)
                {
                    list.Chosen = row;
                    list.Started?.Invoke();
                }
            }
        }

        private bool IsPointedAt(Control control)
        {
            float x = MathF.Floor(pointer.Place.X) - control.X, y = MathF.Floor(pointer.Place.Y) - control.Y;
            return !control.IsDim && x >= 0 && x <= control.Width && y >= 0 && y <= control.Height;
        }

        private bool CanHaveKeys(Control control) =>
            control != null && Controls.Contains(control) && !control.IsHidden && !control.NeverHasKeys;
    }
}
