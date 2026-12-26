using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Which button looks pressed: the one that was clicked last, for a moment. Another click ends it sooner.
    /// </summary>
    internal sealed class PressedLook
    {
        private const double SECONDS = 0.1;

        // Null for none.
        private Control pressed;
        private double left;

        /// <summary>Has a button look pressed from now on, and no other.</summary>
        public void Begin(Control button)
        {
            pressed = button;
            left = SECONDS;
        }

        public bool Has(Control button) => button == pressed;

        public void End() => pressed = null;

        /// <param name="seconds">Those that really passed.</param>
        public void Advance(double seconds)
        {
            left -= seconds;
            if (left <= 0)
            {
                End();
            }
        }
    }
}
