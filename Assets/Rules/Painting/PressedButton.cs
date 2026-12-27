namespace Overdue.Painting
{
    /// <summary>
    /// Presses buttons, and knows which one looks pressed: the one that was pressed last, for a moment. Another one ends
    /// it sooner.
    /// </summary>
    internal sealed class PressedButton
    {
        private const double SECONDS = 0.1;

        // Null for none.
        private PushButton pressed;
        private double left;

        /// <summary>Has a button look pressed from now on, and no other, and asks it. That can change everything.</summary>
        public void Press(PushButton button)
        {
            pressed = button;
            left = SECONDS;
            button.Clicked?.Invoke();
        }

        public bool Is(Control control) => control == pressed;

        /// <summary>A control goes away.</summary>
        public void Forget(Control control) => pressed = control == pressed ? null : pressed;

        /// <param name="seconds">Those that really passed.</param>
        public void Advance(double seconds)
        {
            left -= seconds;
            if (left <= 0)
            {
                pressed = null;
            }
        }
    }
}
