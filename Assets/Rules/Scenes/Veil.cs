using System.Numerics;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// The colour over the view. There is one for all scripts and dialogs, and it goes from one colour to the next. A
    /// level comes out of the black by it.
    /// </summary>
    internal sealed class Veil
    {
        // How a level begins: so many pictures are black, however long they take, and then it clears.
        private const int BLACK_PICTURES = 3;
        private const float CLEARING_SECONDS = 0.5f;

        private static readonly Vector4 BLACK = Vector4.UnitW;

        private readonly Clock clock;
        private Vector4 from;
        private Vector4 to;

        // What is seen of it now, or will be in the next picture that has not to be black.
        private Vector4 seen;

        // How many pictures still have to be black.
        private int blackPictures;

        private double begun;
        private float length;

        public Veil(Clock clock)
        {
            this.clock = clock;
        }

        /// <summary>Whether it only makes the picture brighter. That stays from level to level.</summary>
        public bool IsAdded { get; set; }

        /// <summary>
        /// Goes from the colour that is seen to another one, which stays. While the pictures have to be black it waits,
        /// and begins behind them.
        /// </summary>
        /// <param name="seconds">With 0 it is there at once.</param>
        public void GoTo(in Vector4 color, float seconds)
        {
            from = seen;
            to = color;
            begun = clock.Now;
            length = seconds;
            if (!(seconds > 0f))
            {
                Arrive();
            }
        }

        /// <summary>It is at its end at once, and no picture has to be black any more.</summary>
        public void End()
        {
            blackPictures = 0;
            Arrive();
        }

        /// <summary>A level begins: it is black, and clears unless somebody asks for another colour.</summary>
        public void ComeOutOfBlack()
        {
            seen = BLACK;
            GoTo(Vector4.Zero, CLEARING_SECONDS);
            blackPictures = BLACK_PICTURES;
        }

        /// <summary>One picture. How often it is asked counts as a level begins.</summary>
        public void Show(Shown shown)
        {
            shown.IsVeilAdded = IsAdded;
            if (blackPictures > 0)
            {
                // No time passes for it in these.
                blackPictures--;
                begun = clock.Now;
                shown.Veil = BLACK;
                return;
            }

            if (length > 0f)
            {
                double share = (clock.Now - begun) / length;
                seen = Between.Colors(from, to, (float)share);
                if (share >= 1.0)
                {
                    Arrive();
                }
            }

            shown.Veil = seen;
        }

        private void Arrive()
        {
            seen = to;
            length = 0f;
        }
    }
}
