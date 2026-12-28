using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board of buttons and fields that does what the real one does: pointing, clicking, Enter and the ways. The
    /// first control lies over the others, and one has the pixels behind its right and lower sides too.
    /// </summary>
    internal sealed class BenchBoard : IControlBoard
    {
        private const float INSIDE = 5f;

        private readonly Pointer pointer;
        private Control withKeys;
        private bool wasDown;

        public BenchBoard(Pointer pointer)
        {
            this.pointer = pointer;
        }

        public List<Control> Controls { get; } = new List<Control>();

        public BarLook Bars { get; set; }

        public Control PointedAt { get; private set; }

        public Control WithKeys
        {
            get => withKeys;
            set
            {
                Control loser = withKeys;
                withKeys = CanHaveKeys(value) ? value : null;
                if (loser != withKeys && loser is EditField field)
                {
                    field.Finished?.Invoke();
                }
            }
        }

        /// <summary>The one that is not hidden with its upper left corner there.</summary>
        public Control At(int x, int y) => Controls.Single(one => !one.IsHidden && one.X == x && one.Y == y);

        public bool Has(int x, int y) => Controls.Any(one => !one.IsHidden && one.X == x && one.Y == y);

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
            withKeys = withKeys?.IsHidden == true ? null : withKeys;
            bool isDown = (pointer.Buttons & 1) != 0, hasChanged = isDown != wasDown;
            wasDown = isDown;
            PointedAt = isPointers ? Controls.FirstOrDefault(IsPointedAt) : null;
            if (!isPointers || !hasChanged)
            {
                return;
            }

            if (isDown)
            {
                WithKeys = PointedAt;
                (PointedAt as PushButton)?.Clicked?.Invoke();
            }
            else
            {
                (PointedAt as PushButton)?.Released?.Invoke();
            }
        }

        public bool Offer(string key, HeldKeys held)
        {
            if (withKeys is PushButton button && key == "ENTER")
            {
                button.Clicked?.Invoke();
                return true;
            }

            return withKeys is EditField && key != "TAB" && key != "UPARROW" && key != "DOWNARROW";
        }

        public bool Walk(string key, HeldKeys held)
        {
            var passed = new HashSet<Control>();
            Control at = withKeys;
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

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        public void Write(TextBox box, string text) => throw new NotSupportedException();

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

        private bool IsPointedAt(Control control)
        {
            float x = MathF.Floor(pointer.Place.X) - control.X, y = MathF.Floor(pointer.Place.Y) - control.Y;
            return !control.IsDim && !control.IsHidden && x >= 0 && x <= control.Width && y >= 0 && y <= control.Height;
        }

        private bool CanHaveKeys(Control control) =>
            control != null && Controls.Contains(control) && !control.IsHidden && !control.NeverHasKeys;
    }
}
