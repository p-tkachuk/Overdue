using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Dialogs
{
    /// <summary>Paints controls, and has the player work them.</summary>
    public sealed class ControlBoard : IControlBoard
    {
        private const int LEFT_BUTTON = 1;

        private readonly IPainter painter;
        private readonly Pointer pointer;
        private readonly Clock clock;
        private readonly ButtonPainter buttonPainter;
        private readonly BoxPainter boxPainter;
        private readonly BarPainter barPainter;

        // In the order in which they were added.
        private readonly List<Control> controls = new List<Control>();
        private readonly PressedLook pressed = new PressedLook();

        private Control withKeys;

        // The pixel that the pointer was on in the last frame, and whether the button was down.
        private Vector2 pixel;
        private bool wasDown;

        // The scroll bar on which the button went down, until it goes up; null for none.
        private HeldBar held;

        public ControlBoard(IPainter painter, Pointer pointer, Clock clock)
        {
            this.painter = painter;
            this.pointer = pointer;
            this.clock = clock;
            buttonPainter = new ButtonPainter(painter);
            boxPainter = new BoxPainter(painter);
            barPainter = new BarPainter(painter);
        }

        public Control PointedAt { get; private set; }

        public Control WithKeys
        {
            get => withKeys;
            set => withKeys = value != null && CanHaveKeys(value) && controls.Contains(value) ? value : null;
        }

        public void Add(Control control)
        {
            if (!controls.Contains(control))
            {
                controls.Add(control);
            }
        }

        public void Remove(Control control)
        {
            if (!controls.Remove(control))
            {
                return;
            }

            if (pressed.Has(control))
            {
                pressed.End();
            }

            PointedAt = PointedAt == control ? null : PointedAt;
            withKeys = withKeys == control ? null : withKeys;
            held = held?.Box == control ? null : held;
        }

        public void Clear()
        {
            controls.Clear();
            pressed.End();
            PointedAt = null;
            withKeys = null;
            held = null;
        }

        public void Write(TextBox box, string text) =>
            LineBreaker.Break(text, painter.Font(box.Font), box.Width, box.Lines);

        public void Frame(bool isPointers)
        {
            pressed.Advance(clock.RealSeconds);
            pixel = new Vector2(MathF.Floor(pointer.Place.X), MathF.Floor(pointer.Place.Y));
            bool isDown = (pointer.Buttons & LEFT_BUTTON) != 0;
            bool hasChanged = isDown != wasDown;
            wasDown = isDown;
            PointedAt = isPointers ? FindUnderPointer() : null;
            held = isPointers && isDown ? held : null;
            held?.Follow(pixel);

            // What is called can change everything here, so nothing follows it.
            if (isPointers && hasChanged && isDown)
            {
                Click(PointedAt);
            }
            else if (isPointers && hasChanged && PointedAt is PushButton button)
            {
                button.Released?.Invoke();
            }
        }

        public bool Press(string key)
        {
            if (withKeys == null)
            {
                return false;
            }

            switch (key)
            {
                case "ESCAPE":
                    withKeys = null;
                    break;
                case "TAB":
                    PassKeysOn();
                    break;
                case "ENTER" when withKeys is PushButton button:
                    Press(button);
                    break;
                default:
                    (withKeys as TextBox)?.Press(key);
                    break;
            }

            return true;
        }

        public void Paint(List<Cutout> to)
        {
            // The first lies over the others.
            for (int index = controls.Count - 1; index >= 0; index--)
            {
                Control control = controls[index];
                if (control.IsUnseen)
                {
                    continue;
                }

                switch (control)
                {
                    case PushButton button:
                        buttonPainter.Paint(to, button, LookOf(button));
                        break;
                    case TextBox box:
                        boxPainter.Paint(
                            to, box, held?.Box == box ? held : null, box == PointedAt ? pixel : (Vector2?)null);
                        break;
                    case ProgressBar bar:
                        barPainter.Paint(to, bar);
                        break;
                }
            }
        }

        private static bool CanHaveKeys(Control control) => !control.NeverHasKeys && !(control is ProgressBar);

        private static bool Encloses(Control control, Vector2 pixel)
        {
            int height = control is TextBox box ? box.ShownHeight() : control.Height;
            return pixel.X >= control.X && pixel.X <= control.X + control.Width
                && pixel.Y >= control.Y && pixel.Y <= control.Y + height;
        }

        private Control FindUnderPointer()
        {
            foreach (Control control in controls)
            {
                if (!control.IsDim && Encloses(control, pixel))
                {
                    return control;
                }
            }

            return null;
        }

        /// <param name="control">Null for none.</param>
        private void Click(Control control)
        {
            WithKeys = control;
            if (control is PushButton button)
            {
                Press(button);
            }
            else if (control is TextBox box && ScrollBar.IsThere(box))
            {
                held = new HeldBar(box, pixel);
            }
        }

        private void Press(PushButton button)
        {
            pressed.Begin(button);
            button.Clicked?.Invoke();
        }

        // To the one before in the row, round from the first to the last. It keeps them when there is no other.
        private void PassKeysOn()
        {
            int from = controls.IndexOf(withKeys);
            for (int step = 1; step < controls.Count; step++)
            {
                Control next = controls[(from - step + controls.Count) % controls.Count];
                if (!next.IsDim && CanHaveKeys(next))
                {
                    withKeys = next;
                    return;
                }
            }
        }

        private ButtonLook LookOf(PushButton button)
        {
            if (pressed.Has(button))
            {
                return ButtonLook.Pressed;
            }

            if (button.IsDim)
            {
                return ButtonLook.Dim;
            }

            if (button == withKeys)
            {
                return ButtonLook.WithKeys;
            }

            return button == PointedAt ? ButtonLook.PointedAt : ButtonLook.Usual;
        }
    }
}
