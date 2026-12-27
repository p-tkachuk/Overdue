using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>One line of the credits: a text in the middle, or one at the left and one at the right.</summary>
    internal sealed class CreditLine
    {
        private const char BETWEEN = ';';

        private readonly CreditPart left;
        private readonly CreditPart right;

        /// <param name="line">As the file has it.</param>
        public CreditLine(string line)
        {
            int cut = line.IndexOf(BETWEEN);
            string first = cut < 0 ? line : line.Substring(0, cut);
            string second = cut < 0 ? string.Empty : line.Substring(cut + 1);
            left = first.Length > 0 ? new CreditPart(first, false, second.Length == 0) : null;
            right = second.Length > 0 ? new CreditPart(second, true, first.Length == 0) : null;
        }

        /// <param name="alpha">From 0 to 1.</param>
        public void Paint(List<Cutout> to, IPainter painter, int y, float alpha)
        {
            left?.Paint(to, painter, y, alpha);
            right?.Paint(to, painter, y, alpha);
        }
    }

    /// <summary>The left or the right text of a line of the credits, with what the sign before it says.</summary>
    internal sealed class CreditPart
    {
        private const char HEADING = '@', BRIGHT = '*', FROM_LEFT = '<', TO_RIGHT = '>';

        private const string USUAL_FONT = "_standardthin", HEADING_FONT = "_main12";

        // Where a text begins, ends or has its middle; the first of each for the left part, the second for the right.
        private const int BEGIN = 205, SECOND_BEGIN = 432, END = 392, SECOND_END = 640;
        private const int MIDDLE = 298, SECOND_MIDDLE = 526, MIDDLE_ALONE = 412;

        private const float FULL = 255f;

        private static readonly Vector4 ORANGE = new Vector4(1f, 153f / FULL, 25f / FULL, 1f);
        private static readonly Vector4 GREY = new Vector4(160f / FULL, 160f / FULL, 160f / FULL, 1f);

        private readonly string text;
        private readonly char sign;
        private readonly bool isRight;
        private readonly bool isAlone;

        /// <param name="written">The text behind its sign, if it has one.</param>
        /// <param name="isAlone">Whether the line has no other part.</param>
        public CreditPart(string written, bool isRight, bool isAlone)
        {
            this.isRight = isRight;
            this.isAlone = isAlone;
            sign = written[0];
            bool hasSign = sign == HEADING || sign == BRIGHT || sign == FROM_LEFT || sign == TO_RIGHT;
            text = hasSign ? written.Substring(1) : written;
        }

        public void Paint(List<Cutout> to, IPainter painter, int y, float alpha)
        {
            IFont font = painter.Font(sign == HEADING ? HEADING_FONT : USUAL_FONT);
            Vector4 color = sign == HEADING || sign == BRIGHT ? ORANGE : GREY;
            color.W = alpha;
            font.Line(to, text, Left(font.Width(text)), y, color);
        }

        private int Left(int width)
        {
            if (sign == FROM_LEFT)
            {
                return isRight ? SECOND_BEGIN : BEGIN;
            }

            if (sign == TO_RIGHT)
            {
                return (isRight ? SECOND_END : END) - width;
            }

            int middle = isRight ? SECOND_MIDDLE : MIDDLE;
            return (isAlone ? MIDDLE_ALONE : middle) - width / 2;
        }
    }
}
