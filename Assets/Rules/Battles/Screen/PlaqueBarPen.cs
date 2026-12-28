using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// Paints the pieces of which the bars of a plaque are put together. Places are counted from the left side of the
    /// bar. A piece may reach over its ends.
    /// </summary>
    internal readonly struct PlaqueBarPen
    {
        /// <summary>How wide a bar is.</summary>
        public const int LENGTH = 94;

        private const int HEIGHT = 15;
        private const int FOOT = HEIGHT - 1;

        // The three boxes of a strip.
        private const int UPPER = 1, UPPER_HEIGHT = 4;
        private const int MIDDLE = 5, MIDDLE_HEIGHT = 6;
        private const int LOWER = 11, LOWER_HEIGHT = 3;

        private const int FIRST_LINE = 2, LAST_LINE = 12, LINE_STEP = 2;

        /// <param name="x">The left side of the bar on the screen.</param>
        /// <param name="y">Its top.</param>
        public PlaqueBarPen(List<Cutout> to, int x, int y)
        {
            To = to;
            X = x;
            Y = y;
        }

        public List<Cutout> To { get; }

        public int X { get; }

        public int Y { get; }

        /// <summary>
        /// How many pixels of a bar a value takes. That the share is a float and the product is not decides about a
        /// pixel here and there.
        /// </summary>
        /// <param name="most">The value of a full bar.</param>
        public static int Pixels(float value, float most) => PixelsOf(Share(value, most));

        public static float Share(float value, float most) => (float)(value / most);

        /// <summary>How many pixels a share of a bar has.</summary>
        public static int PixelsOf(float share) => (int)((double)share * LENGTH);

        /// <summary>The empty bar.</summary>
        public void Ground() => PlaqueBox.Add(To, X, Y, LENGTH, HEIGHT, PlaqueColor.BLACK);

        /// <param name="width">Below 0 it goes as far to the left of its left side instead.</param>
        public void Strip(int left, int width, in PlaqueShade shade)
        {
            int x = X + left;
            PlaqueBox.AddShaded(To, x, Y + UPPER, width, UPPER_HEIGHT, shade.Top, shade.Upper);
            PlaqueBox.AddShaded(To, x, Y + MIDDLE, width, MIDDLE_HEIGHT, shade.Upper, shade.Lower);
            PlaqueBox.AddShaded(To, x, Y + LOWER, width, LOWER_HEIGHT, shade.Lower, shade.Foot);
        }

        /// <summary>Six thin lines one above the other.</summary>
        /// <param name="outer">The colour of the first and of the last one.</param>
        /// <param name="inner">That of those between them.</param>
        public void Lines(int left, int width, in Vector4 outer, in Vector4 inner)
        {
            for (int line = FIRST_LINE; line <= LAST_LINE; line += LINE_STEP)
            {
                bool isOuter = line == FIRST_LINE || line == LAST_LINE;
                PlaqueBox.Add(To, X + left, Y + line, width, 1, isOuter ? outer : inner);
            }
        }

        /// <summary>A white frame. Its right side is one pixel behind its width.</summary>
        public void Frame(int left, int width)
        {
            int x = X + left;
            PlaqueBox.Add(To, x, Y, width + 1, 1, PlaqueColor.WHITE);
            PlaqueBox.Add(To, x, Y + FOOT, width + 1, 1, PlaqueColor.WHITE);
            PlaqueBox.Add(To, x, Y, 1, HEIGHT, PlaqueColor.WHITE);
            PlaqueBox.Add(To, x + width, Y, 1, HEIGHT, PlaqueColor.WHITE);
        }
    }
}
