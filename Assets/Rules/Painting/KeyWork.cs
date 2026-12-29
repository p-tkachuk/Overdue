using System.Collections.Generic;
using Overdue.Settings;

namespace Overdue.Painting
{
    /// <summary>What the player does with the keys while one of the controls of a board has them.</summary>
    internal sealed class KeyWork
    {
        private readonly IPainter painter;
        private readonly List<Control> controls;
        private readonly KeyHolder keys;
        private readonly PressedButton pressed;
        private readonly SliderWork sliders;
        private readonly Choices choices;

        /// <param name="controls">Those of the board, in the order in which they were added.</param>
        public KeyWork(
            IPainter painter, List<Control> controls, KeyHolder keys, PressedButton pressed, SliderWork sliders,
            Choices choices)
        {
            this.painter = painter;
            this.controls = controls;
            this.keys = keys;
            this.pressed = pressed;
            this.sliders = sliders;
            this.choices = choices;
        }

        /// <summary>A key goes down. What is asked then can change everything.</summary>
        /// <returns>Whether a control has the keys.</returns>
        public bool Press(string key, HeldKeys held)
        {
            Control control = keys.Current;
            if (control == null)
            {
                return false;
            }

            switch (key)
            {
                case "ESCAPE":
                case "ENTER" when control is EditField:
                    keys.Give(null);
                    break;
                case "TAB":
                    PassOn(control);
                    break;
                default:
                    Work(control, key, held);
                    break;
            }

            return true;
        }

        /// <summary>The same when the kind of the control goes by the key. Else nothing happens.</summary>
        /// <returns>Whether it does.</returns>
        public bool Offer(string key, HeldKeys held)
        {
            Control control = keys.Current;
            return control != null && OfferedKeys.GoesBy(control, key, held) && Press(key, held);
        }

        /// <summary>The player types a letter.</summary>
        /// <returns>Whether a control has the keys.</returns>
        public bool Type(char letter)
        {
            Control control = keys.Current;
            if (control is EditField field)
            {
                EditorOf(field).Type(letter);
            }
            else if (control is ListBox list && ScrolledRows.TryOf(list, painter, out ScrolledRows rows))
            {
                ListWorker.Type(list, rows, letter);
            }

            return control != null;
        }

        // To the one before in the row, round from the first to the last. It keeps them when there is no other.
        private void PassOn(Control control)
        {
            int from = controls.IndexOf(control);
            for (int step = 1; step < controls.Count; step++)
            {
                Control next = controls[(from - step + controls.Count) % controls.Count];
                if (!next.IsDim && KeyHolder.CanHave(next))
                {
                    keys.Give(next);
                    return;
                }
            }
        }

        // What a key does that means something else to each kind of controls.
        private void Work(Control control, string key, HeldKeys held)
        {
            if (control is PushButton button)
            {
                if (key == "ENTER")
                {
                    pressed.Press(button);
                }
            }
            else if (control is EditField field)
            {
                EditorOf(field).Press(key);
            }
            else if (control is NumberSlider slider)
            {
                sliders.Press(slider, key, held);
            }
            else if (ScrolledRows.TryOf(control, painter, out ScrolledRows rows))
            {
                if (control is RowList list && !(choices.ScrollsListsByWheel && OfferedKeys.IsWheel(key)))
                {
                    ListWorker.Press(list, rows, key);
                }
                else
                {
                    BoxKeys.Press(rows, key);
                }
            }
        }

        private FieldEditor EditorOf(EditField field) => new FieldEditor(field, painter.Font(field.Font));
    }
}
