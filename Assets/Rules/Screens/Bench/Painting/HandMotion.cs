using Overdue.Chance;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// Which of its two pictures a bug in the player's hand has now. They change by chance, whether he carries one or
    /// not, and go on from menu to menu.
    /// </summary>
    internal sealed class HandMotion
    {
        // How long a picture stays, in thousandths of a second: so many at least, and up to so many more.
        private const float LEAST = 30f, SPREAD = 150f;
        private const float THOUSAND = 1000f;

        private readonly Clock clock;
        private readonly Dice dice;
        private float secondsLeft;
        private bool isSecond;

        public HandMotion(Clock clock, Dice dice)
        {
            this.clock = clock;
            this.dice = dice;
        }

        public string Picture => isSecond ? BenchPictures.SECOND_HAND : BenchPictures.FIRST_HAND;

        /// <summary>One frame in which the bench is painted.</summary>
        public void Frame()
        {
            secondsLeft -= clock.RealSeconds;
            if (secondsLeft <= 0f)
            {
                isSecond = !isSecond;
                secondsLeft = (int)(dice.Share() * SPREAD + LEAST) / THOUSAND;
            }
        }
    }
}
