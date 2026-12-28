using System;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Skills
{
    /// <summary>
    /// Which place for photographs the camera shows, counted from 0. It is the same one from story to story.
    /// </summary>
    internal sealed class ShownPlace
    {
        private const int LAST = Photographs.COUNT - 1;

        // The mark of the place blinks: in so many seconds of the game's time it is dark first, and then lit.
        private const double BLINK = 0.5;
        private const double DARK = 0.3;

        // For so long it is lit in any case when the player has chosen a place.
        private const double LIT_WHEN_CHOSEN = 0.3;

        private readonly Clock clock;

        private bool wasShown;
        private double chosenAt = double.NegativeInfinity;

        public ShownPlace(Clock clock)
        {
            this.clock = clock;
        }

        public int Number { get; private set; }

        public bool IsLit => clock.Now - chosenAt < LIT_WHEN_CHOSEN || clock.Now % BLINK >= DARK;

        /// <summary>
        /// The camera comes out. The first time it shows the first empty place, or the first of all when none is empty.
        /// </summary>
        public void Show(Photographs photographs)
        {
            if (wasShown)
            {
                return;
            }

            wasShown = true;
            for (int place = 0; place < Photographs.COUNT; place++)
            {
                if (photographs[place] == null)
                {
                    Number = place;
                    return;
                }
            }
        }

        /// <summary>To the place before. Before the first comes the last.</summary>
        public void GoBack() => Choose(Number == 0 ? LAST : Number - 1);

        /// <summary>To the place behind. Behind the last comes the first.</summary>
        public void GoOn() => Choose(Number == LAST ? 0 : Number + 1);

        /// <summary>To the first place for a number below 0, and to the last for one that is too high.</summary>
        public void GoTo(double number) => Choose((int)Math.Clamp(number, 0.0, LAST));

        private void Choose(int place)
        {
            Number = place;
            chosenAt = clock.Now;
        }
    }
}
