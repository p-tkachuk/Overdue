using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// A text that is broken into lines between its words and at line feeds. Each line stands in the middle of a width.
    /// </summary>
    internal readonly struct MiddleText
    {
        private const char SPACE = ' ';
        private const char LINE_FEED = '\n';

        private readonly FontSheet sheet;
        private readonly string text;
        private readonly int width;

        /// <param name="width">What every line has to be less wide than.</param>
        public MiddleText(FontSheet sheet, string text, int width)
        {
            this.sheet = sheet;
            this.text = text;
            this.width = width;
        }

        public int CountLines()
        {
            int lines = 0;
            for (int at = 0; at < text.Length; at = LineFrom(at).Next)
            {
                lines++;
            }

            return lines;
        }

        /// <param name="x">The left side of the width.</param>
        /// <param name="y">The top of the first line.</param>
        public void Write(List<Cutout> to, int x, int y, in Vector4 color)
        {
            int at = 0;
            for (int top = y; at < text.Length; top += sheet.Height)
            {
                (int end, int next, int lineWidth) = LineFrom(at);
                int left = x + width / 2 - lineWidth / 2;
                for (; at < end; at++)
                {
                    sheet.Paint(to, text[at], left, top, color);
                    left += Step(at);
                }

                at = next;
            }
        }

        // Where the line that begins somewhere ends, where the next one begins, and how wide it is. A word that is too
        // wide for a line is broken where the room ends, but every line has at least a letter of it.
        private (int End, int Next, int Width) LineFrom(int start)
        {
            int space = -1;
            int widthToSpace = 0;
            int reach = 0;
            int at = start;
            for (; at < text.Length; at++)
            {
                if (text[at] == LINE_FEED)
                {
                    return (at, at + 1, reach);
                }

                if (text[at] == SPACE)
                {
                    (space, widthToSpace) = (at, reach);
                }

                if (reach + Step(at) >= width)
                {
                    break;
                }

                reach += Step(at);
            }

            if (at == text.Length)
            {
                return (at, at, reach);
            }

            if (space >= 0)
            {
                return (space, space + 1, widthToSpace);
            }

            return at > start ? (at, at, reach) : (start + 1, start + 1, Step(start));
        }

        private int Step(int at) => sheet.WidthOf(text[at]) + SheetFont.GAP;
    }
}
