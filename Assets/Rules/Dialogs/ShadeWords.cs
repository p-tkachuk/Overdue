using System.Numerics;
using Overdue.Asking;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Reads a line that fills a rectangle with a colour that gets darker to three of its corners.</summary>
    internal static class ShadeWords
    {
        /// <summary>How many words such a line has.</summary>
        public const int COUNT = 6;

        // Where it has them, behind the left side and the top.
        private const int RIGHT = 2;
        private const int END = 3;
        private const int COLOR = 4;
        private const int ALPHA = 5;

        // How much of the colour the corners have, in tenths. The upper right one has all.
        private const int UPPER_LEFT = 7;
        private const int LOWER_RIGHT = 5;
        private const int LOWER_LEFT = 3;
        private const int TENTHS = 10;

        private const int BYTE = 255;
        private const int BITS_OF_BYTE = 8;
        private const int TIMES = 3;

        public static Cutout Paint(ICall call)
        {
            var from = new Vector2(call.Whole(0), call.Whole(1));
            var to = new Vector2(call.Whole(RIGHT), call.Whole(END));
            int color = call.Whole(COLOR);
            int alpha = call.Held(ALPHA, 0, BYTE);
            return new Cutout(
                null, new CutoutCorner(from, ColorOf(Darker(color, UPPER_LEFT), alpha)),
                new CutoutCorner(new Vector2(to.X, from.Y), ColorOf(color, alpha)),
                new CutoutCorner(to, ColorOf(Darker(color, LOWER_RIGHT), alpha)),
                new CutoutCorner(new Vector2(from.X, to.Y), ColorOf(Darker(color, LOWER_LEFT), alpha)),
                Vector2.Zero, Vector2.Zero);
        }

        // The game takes eight bits three times, each time from one bit higher on, where it means the three colours.
        // Red comes out much darker, green hardly and blue not at all, and so it has always looked.
        private static int Darker(int color, int tenths)
        {
            for (int bit = 0; bit < TIMES; bit++)
            {
                int part = ((color >> bit) & BYTE) * tenths / TENTHS;
                color = (color & ~(BYTE << bit)) | (part << bit);
            }

            return color;
        }

        // Red is lowest in the number.
        private static Vector4 ColorOf(int color, int alpha) => new Vector4(
            color & BYTE, (color >> BITS_OF_BYTE) & BYTE, (color >> (2 * BITS_OF_BYTE)) & BYTE, alpha) / byte.MaxValue;
    }
}
