using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints boxes of text.</summary>
    internal sealed class BoxPainter
    {
        // How far the lines stand from the left side, and how far a rule stays from the right one.
        private const int BEFORE_LINES = 2;
        private const int BEHIND_RULE = 2;

        // A line that begins so is a rule.
        private const string RULE = "//-";
        private const int RULE_HEIGHT = 2;

        private readonly IPainter painter;
        private readonly ScrollBarPainter bars;

        public BoxPainter(IPainter painter, ScrollBarPainter bars)
        {
            this.painter = painter;
            this.bars = bars;
        }

        /// <param name="barLook">Null for the usual one.</param>
        public void Paint(List<Cutout> to, TextBox box, in ControlUse use, BarLook barLook)
        {
            ScrolledRows.TryOf(box, painter, out ScrolledRows rows);
            if (box.HasFrame)
            {
                ControlFrame.Paint(to, box, rows.Height);
            }

            PaintLines(to, box, rows);
            bars.Paint(to, rows, use, barLook);
        }

        private void PaintLines(List<Cutout> to, TextBox box, in ScrolledRows rows)
        {
            IFont font = painter.Font(box.Font);
            Vector4 color = ControlColors.OfText(box.TextColor, false, false);
            int left = box.X + BEFORE_LINES;
            int room = box.Width - BEFORE_LINES - rows.BarWidth;
            for (int row = 0; row < rows.Shown; row++)
            {
                int line = box.Top + row;
                if (!rows.IsShown(line))
                {
                    continue;
                }

                int top = rows.TopOf(line);
                if (box.Lines[line].StartsWith(RULE, StringComparison.Ordinal))
                {
                    int ruleTop = top + box.LineHeight / 2 - RULE_HEIGHT;
                    ColorFill.Add(to, left, ruleTop, left + room - BEHIND_RULE, ruleTop + RULE_HEIGHT, color);
                }
                else
                {
                    font?.Cut(to, box.Lines[line], left, top + (box.LineHeight - font.Height) / 2, room, color);
                }
            }
        }
    }
}
