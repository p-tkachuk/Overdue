using System.Numerics;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// The colour over the view. There is one for all scripts and dialogs, and it goes from one colour to the next.
    /// </summary>
    internal sealed class Veil
    {
        private readonly Clock clock;
        private Vector4 from;
        private Vector4 to;

        // What is seen of it now, or will be in the next frame.
        private Vector4 seen;

        private double begun;
        private float length;

        public Veil(Clock clock)
        {
            this.clock = clock;
        }

        /// <summary>Whether it only makes the picture brighter. That stays from level to level.</summary>
        public bool IsAdded { get; set; }

        /// <summary>Goes from the colour that is seen to another one, which stays.</summary>
        /// <param name="seconds">With 0 it is there at once.</param>
        public void GoTo(in Vector4 color, float seconds)
        {
            from = seen;
            to = color;
            begun = clock.Now;
            length = seconds;
            if (!(seconds > 0f))
            {
                End();
            }
        }

        /// <summary>It is at its end at once.</summary>
        public void End()
        {
            seen = to;
            length = 0f;
        }

        /// <summary>Nothing is over the view.</summary>
        public void Clear()
        {
            to = Vector4.Zero;
            End();
        }

        public void Show(Shown shown)
        {
            if (length > 0f)
            {
                double share = (clock.Now - begun) / length;
                seen = Between.Colors(from, to, (float)share);
                if (share >= 1.0)
                {
                    End();
                }
            }

            shown.Veil = seen;
            shown.IsVeilAdded = IsAdded;
        }
    }
}
