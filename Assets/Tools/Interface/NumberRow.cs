using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.Interface
{
    /// <summary>
    /// A number that can be dragged, stepped or typed: its name, less, the slider, more, the number and what it is
    /// out of. A typed "+50" or "-50" adds or takes. A number that cannot change says why in the slider's place.
    /// </summary>
    internal sealed class NumberRow
    {
        public const float HEIGHT = 48f;

        private const float LABEL_WIDTH = 104f;
        private const float FIELD_WIDTH = 108f;
        private const float NOTE_WIDTH = 124f;
        private const float STEP_SIZE = 30f;
        private const float GAP = 8f;
        private const int SHIFT_FACTOR = 10;

        private readonly Text label;
        private readonly DebugButton less;
        private readonly DebugButton more;
        private readonly Slider slider;
        private readonly InputField field;
        private readonly Text note;
        private readonly Text refusal;
        private readonly Action<long> changed;
        private readonly int step;

        private long value;
        private long least;
        private bool isShowing;

        /// <param name="step">What "less" and "more" change it by, ten times that with Shift.</param>
        /// <param name="changed">Takes the number wanted, which may be out of range.</param>
        public NumberRow(
            DebugKit kit, Transform parent, float x, float y, float width, string name, string help, int step,
            Action<long> changed)
        {
            this.step = step;
            this.changed = changed;
            float middle = y + (HEIGHT - DebugKit.CONTROL_HEIGHT) / 2f;
            float stepTop = y + (HEIGHT - STEP_SIZE) / 2f;
            float sliderLeft = x + LABEL_WIDTH + STEP_SIZE + GAP;
            float sliderWidth = width - LABEL_WIDTH - 2f * STEP_SIZE - FIELD_WIDTH - NOTE_WIDTH - 4f * GAP;
            label = kit.Label(parent, name, 16, TEXT, x, y, LABEL_WIDTH, HEIGHT);
            string stepHelp = $"{help} Hold to go on; Shift for steps of {step * SHIFT_FACTOR}.";
            less = kit.Stepper(parent, "−", x + LABEL_WIDTH, stepTop, STEP_SIZE, stepHelp, () => Step(-1));
            slider = kit.Slider(parent, sliderLeft, middle, sliderWidth, help, moved =>
            {
                if (!isShowing)
                {
                    changed(least + (long)moved);
                }
            });
            more = kit.Stepper(
                parent, "+", sliderLeft + sliderWidth + GAP, stepTop, STEP_SIZE, stepHelp, () => Step(1));
            float fieldLeft = sliderLeft + sliderWidth + STEP_SIZE + 2f * GAP;
            field = kit.Field(parent, fieldLeft, middle, FIELD_WIDTH, string.Empty,
                $"{help} Type a number, or +50 or -50 to add or take.", Take, true);
            note = kit.Label(parent, string.Empty, 14, TEXT_MUTED, fieldLeft + FIELD_WIDTH + GAP, y, NOTE_WIDTH, HEIGHT);
            refusal = kit.Label(parent, string.Empty, 14, TEXT_FAINT, x + LABEL_WIDTH, y, width - LABEL_WIDTH, HEIGHT);
        }

        /// <summary>Shows the number, between two ends of its slider.</summary>
        public void Show(long number, long lowest, long highest, string noted)
        {
            SetOpen(true);
            (value, least) = (number, lowest);
            isShowing = true;
            slider.minValue = 0f;
            slider.maxValue = Math.Max(1L, highest - lowest);
            slider.SetValueWithoutNotify(number - lowest);
            isShowing = false;
            note.text = noted;
            if (!field.isFocused)
            {
                field.SetTextWithoutNotify(Written(number));
            }
        }

        /// <summary>Shows why there is no number to change.</summary>
        public void Refuse(string reason)
        {
            SetOpen(false);
            refusal.text = reason;
        }

        /// <summary>A whole number with its thousands apart.</summary>
        public static string Written(long number) => number.ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>The number that a text means; with a sign, added to the one there is.</summary>
        public static bool TryRead(string text, long now, out long number)
        {
            string plain = text.Replace(",", string.Empty).Replace(" ", string.Empty);
            bool isRead = long.TryParse(plain, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number)
                && Math.Abs(number) <= int.MaxValue;
            if (isRead && (plain[0] == '+' || plain[0] == '-'))
            {
                number += now;
            }

            return isRead;
        }

        private void SetOpen(bool isOpen)
        {
            label.color = isOpen ? TEXT : TEXT_FAINT;
            less.IsShown = more.IsShown = isOpen;
            slider.gameObject.SetActive(isOpen);
            field.transform.parent.gameObject.SetActive(isOpen);
            note.gameObject.SetActive(isOpen);
            refusal.gameObject.SetActive(!isOpen);
        }

        private void Step(int direction)
        {
            bool isShift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            changed(value + direction * step * (isShift ? SHIFT_FACTOR : 1));
        }

        private void Take(string text)
        {
            if (TryRead(text, value, out long wanted) && wanted != value)
            {
                // The click that left the box may be on "more", which goes on from here before the row is shown anew.
                value = wanted;
                changed(wanted);
            }
            else
            {
                // What was typed gives way to the number there is.
                field.SetTextWithoutNotify(Written(value));
            }
        }
    }
}
