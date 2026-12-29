using System.Numerics;
using Overdue.Asking;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Reads a line that fills a rectangle with one colour.</summary>
    internal static class FillWords
    {
        /// <summary>How many words such a line has.</summary>
        public const int COUNT = 8;

        // Where it has them. The place comes first, from the left and from the top.
        private const int WIDTH = 2;
        private const int HEIGHT = 3;
        private const int ALPHA = 4;
        private const int BLUE = 5;
        private const int GREEN = 6;
        private const int RED = 7;

        private const int SCREEN_WIDTH = (int)Cutout.SCREEN_WIDTH;
        private const int SCREEN_HEIGHT = (int)Cutout.SCREEN_HEIGHT;

        public static Cutout Paint(ICall call)
        {
            var from = new Vector2(call.Held(0, 0, SCREEN_WIDTH), call.Held(1, 0, SCREEN_HEIGHT));
            var size = new Vector2(call.Held(WIDTH, 1, SCREEN_WIDTH), call.Held(HEIGHT, 1, SCREEN_HEIGHT));
            Vector4 color = new Vector4(
                Part(call, RED), Part(call, GREEN), Part(call, BLUE), Part(call, ALPHA)) / byte.MaxValue;
            return IsWhole(from, size) ? Cutout.OverAll(color) : new Cutout(from, from + size, color);
        }

        // One over all of the screen is to hide the level, which is also seen beside the screen in a wide window. It may
        // leave out the first line and column.
        private static bool IsWhole(Vector2 from, Vector2 size) =>
            from.X <= 1 && from.Y <= 1 && size == new Vector2(SCREEN_WIDTH, SCREEN_HEIGHT);

        private static int Part(ICall call, int index) => call.Held(index, 0, byte.MaxValue);
    }
}
