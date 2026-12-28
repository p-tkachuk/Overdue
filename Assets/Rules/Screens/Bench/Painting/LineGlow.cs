using System;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// How bright the lines between the nodes are. They get dark and bright in turns, and a turn only goes over into
    /// the next one in a frame in which the bench is painted.
    /// </summary>
    internal sealed class LineGlow
    {
        private const double DARKEST = 0.1, BRIGHTEST = 1.0;

        // Of an alpha, whose most is 255.
        private const double BRIGHTEST_ALPHA = 80.0;
        private const float FULL = 255f;

        private readonly Clock clock;

        // When the menu opened for which the turns are counted; null before the first one.
        private double? openedAt;
        private double beganAt;
        private bool getsDark;

        public LineGlow(Clock clock)
        {
            this.clock = clock;
        }

        /// <summary>The alpha of the lines in this frame.</summary>
        public float Alpha { get; private set; }

        /// <summary>One frame in which the bench is painted.</summary>
        public void Frame(double menuOpenedAt)
        {
            if (openedAt != menuOpenedAt)
            {
                openedAt = beganAt = menuOpenedAt;
                getsDark = true;
            }

            double seconds = clock.RealNow - beganAt;
            Alpha = (float)Math.Truncate(BRIGHTEST_ALPHA * BrightnessAt(seconds)) / FULL;
            if (seconds > 1.0)
            {
                beganAt = clock.RealNow;
                getsDark = !getsDark;
            }
        }

        // The end is told apart, so that it is not missed by what the cosine is off.
        private double BrightnessAt(double seconds)
        {
            if (seconds >= 1.0)
            {
                return getsDark ? DARKEST : BRIGHTEST;
            }

            double way = (BRIGHTEST - DARKEST) * (1.0 - Math.Cos(seconds * Math.PI / 2.0));
            return getsDark ? BRIGHTEST - way : DARKEST + way;
        }
    }
}
