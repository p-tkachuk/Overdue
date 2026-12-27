using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>
    /// Has the player set the numbers of sliders, and knows which one he holds. Whoever is asked then can change
    /// everything, so each time a slider is only asked again when it is still on the board.
    /// </summary>
    internal sealed class SliderWork
    {
        private readonly List<Control> controls;

        // From a click on its bar until the button goes up; null for none.
        private NumberSlider held;

        /// <param name="controls">Those of the board.</param>
        public SliderWork(List<Control> controls)
        {
            this.controls = controls;
        }

        /// <summary>The button goes down on a slider.</summary>
        /// <param name="pixel">Where the pointer is.</param>
        public void Click(NumberSlider slider, Vector2 pixel)
        {
            if (slider.IsOnBar(pixel))
            {
                held = slider;
                Set(slider, slider.NumberAt(pixel));
            }
        }

        /// <summary>One frame of the slider that is held, wherever the pointer is.</summary>
        /// <param name="isPointers">Whether the pointer is for the controls.</param>
        /// <param name="isDown">Whether the button is still down.</param>
        public void Follow(bool isPointers, bool isDown, Vector2 pixel)
        {
            NumberSlider slider = held;
            if (slider == null)
            {
                return;
            }

            if (!isPointers || slider.IsHidden)
            {
                held = null;
            }
            else if (!isDown)
            {
                held = null;
                slider.Settled?.Invoke();
            }
            else if (slider.IsOnBar(pixel))
            {
                Set(slider, slider.NumberAt(pixel));
            }
        }

        /// <summary>A key goes down while the slider has the keys.</summary>
        public void Press(NumberSlider slider, string key, HeldKeys heldKeys)
        {
            if (SliderKeys.NumberAfter(slider, key, heldKeys) is int number)
            {
                Set(slider, number);
                if (controls.Contains(slider))
                {
                    slider.Settled?.Invoke();
                }
            }
        }

        /// <summary>A control has gone from the board.</summary>
        public void Forget(Control control) => held = held == control ? null : held;

        private static void Set(NumberSlider slider, int number)
        {
            bool isAnother = slider.Bar.Value != number;
            slider.Bar.Value = number;
            slider.Bar.Before = number;
            if (isAnother)
            {
                slider.Changed?.Invoke();
            }
        }
    }
}
