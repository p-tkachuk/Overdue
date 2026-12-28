using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// The lines that lead from what a skill costs, on the bar of all costs, to its name. They keep clear of each
    /// other: that of the last skill goes below the bar, and the others above it, one over the other.
    /// </summary>
    internal sealed class SkillLines
    {
        // Where a line leaves the bar: above it, and for the last skill to the right of it, below its middle.
        private const int ABOVE_BAR = 118, RIGHT_OF_BAR = 463, BESIDE_BAR = 126;

        // The bracket before the names, and how far the ways of two lines are apart.
        private const int BRACKET = 502, BAR_TOP = 120, APART_ACROSS = 5, APART_DOWN = 3;

        // How far the bracket begins and ends within the line of a name.
        private const int BRACKET_TOP = 2, BRACKET_END = 3;

        private readonly SheetPen pen;

        public SkillLines(SheetPen pen)
        {
            this.pen = pen;
        }

        /// <param name="at">Where on the bar the cost is, from the left of the screen.</param>
        /// <param name="left">How many skills are left with this one: 1 for the last one.</param>
        /// <param name="top">The top of the name.</param>
        /// <param name="height">How high a line of text is.</param>
        public void Paint(List<Cutout> to, int at, int left, int top, int height, in Vector4 color)
        {
            int turn = BRACKET - APART_ACROSS * left;
            int middle = top - 1 + height / 2;
            if (left > 1)
            {
                int over = BAR_TOP - APART_DOWN * left;
                pen.Draw(to, at, over, at, ABOVE_BAR, color);
                pen.Draw(to, at, over, turn, over, color);
                pen.Draw(to, turn, over, turn, middle, color);
            }
            else
            {
                pen.Draw(to, RIGHT_OF_BAR, BESIDE_BAR, turn, BESIDE_BAR, color);
                pen.Draw(to, turn, BESIDE_BAR, turn, middle, color);
            }

            pen.Draw(to, turn, middle, BRACKET, middle, color);
            pen.Draw(to, BRACKET, top + BRACKET_TOP, BRACKET, top - BRACKET_END + height, color);
        }
    }
}
