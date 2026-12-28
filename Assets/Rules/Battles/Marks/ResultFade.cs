using System;

namespace Overdue.Battles
{
    /// <summary>How what is painted behind a battle slides into its place and comes to be seen.</summary>
    internal static class ResultFade
    {
        private const double SLIDES = 0.4, COMES = 0.9;

        private const double QUARTER_TURN = 90.0;

        /// <summary>A place on its way from one to another, which it reaches ever more slowly.</summary>
        /// <param name="seconds">Since it began.</param>
        public static int Slide(int from, int to, double seconds) => seconds >= SLIDES
            ? to
            : (int)(from + (to - from) * MarkAngles.Sine(QUARTER_TURN * seconds / SLIDES));

        /// <summary>The alpha of what comes evenly.</summary>
        public static float Come(double seconds) => (float)Math.Min(seconds / COMES, 1.0);
    }
}
