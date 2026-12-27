using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints the line of help at the foot of the screen.</summary>
    internal sealed class HelpLinePainter
    {
        // It is made of squares out of one picture: one at its left end, one that comes again and again, and one at its
        // right end, which lies over the last of those.
        private const string PICTURE = PanelLook.FOLDER + "borders.bmp";
        private const int SQUARE = 19;
        private const int TOP = 460;
        private const int LAST_BETWEEN = 608;
        private const int RIGHT_END = 621;
        private static readonly Vector2 LEFT_PART = new Vector2(SQUARE, SQUARE);
        private static readonly Vector2 PART_BETWEEN = new Vector2(SQUARE, 2 * SQUARE);
        private static readonly Vector2 RIGHT_PART = new Vector2(SQUARE, 0f);

        private const int TEXT_LEFT = 6;
        private const int TEXT_BELOW = 1;

        private readonly IPainter painter;

        public HelpLinePainter(IPainter painter)
        {
            this.painter = painter;
        }

        /// <param name="text">Null or empty for the line alone.</param>
        public void Paint(List<Cutout> to, string font, string text, in Vector4 color)
        {
            AddSquare(to, 0, LEFT_PART);
            for (int x = SQUARE; x <= LAST_BETWEEN; x += SQUARE)
            {
                AddSquare(to, x, PART_BETWEEN);
            }

            AddSquare(to, RIGHT_END, RIGHT_PART);
            if (!string.IsNullOrEmpty(text) && painter.Font(font) is IFont letters)
            {
                letters.Line(to, text, TEXT_LEFT, TOP + TEXT_BELOW + (SQUARE - letters.Height) / 2, color);
            }
        }

        private void AddSquare(List<Cutout> to, int x, Vector2 part) =>
            painter.Part(to, PICTURE, new Vector2(x, TOP), part, new Vector2(SQUARE, SQUARE));
    }
}
