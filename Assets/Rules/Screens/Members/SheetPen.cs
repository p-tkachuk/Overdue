using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Paints what the sheets have in common: boxes, thin lines, and texts in their one font. Without the font no text
    /// is written.
    /// </summary>
    internal sealed class SheetPen
    {
        /// <summary>The font of all that is written, and of the titles of the bars.</summary>
        public const string FONT = "_anox10";

        private readonly IPainter painter;
        private readonly IPanels panels;

        public SheetPen(IPainter painter, IPanels panels)
        {
            this.painter = painter;
            this.panels = panels;
        }

        /// <summary>How high a line of text is; 0 without the font.</summary>
        public int Height => Font?.Height ?? 0;

        private IFont Font => painter.Font(FONT);

        /// <summary>Adds a black rectangle and a frame with a title round it.</summary>
        public void Box(List<Cutout> to, Vector2 from, Vector2 size, string title, bool isCentered = false)
        {
            to.Add(new Cutout(from, from + size, SheetColors.BLACK));
            panels.Panel(to, from, size, title, false, isCentered);
        }

        /// <summary>Writes a text whose middle is at a place.</summary>
        public void WriteAround(List<Cutout> to, string text, int middle, int top, in Vector4 color)
        {
            IFont font = Font;
            font?.Line(to, text, middle - font.Width(text) / 2, top, color);
        }

        /// <summary>Writes a text that ends at a place.</summary>
        public void WriteUpTo(List<Cutout> to, string text, int right, int top, in Vector4 color)
        {
            IFont font = Font;
            font?.Line(to, text, right - font.Width(text), top, color);
        }

        public void Write(List<Cutout> to, string text, int left, int top, in Vector4 color) =>
            Font?.Line(to, text, left, top, color);

        /// <summary>Writes as much of a text as there is room for.</summary>
        public void WriteWithin(List<Cutout> to, string text, int left, int top, int width, in Vector4 color) =>
            Font?.Cut(to, text, left, top, width, color);

        /// <summary>
        /// Adds a line from one point to another, whichever of them is further up or to the left. It is a rectangle,
        /// and at least 1 wide and high.
        /// </summary>
        public void Draw(List<Cutout> to, int x, int y, int otherX, int otherY, in Vector4 color)
        {
            var from = new Vector2(Math.Min(x, otherX), Math.Min(y, otherY));
            var size = new Vector2(Math.Max(1, Math.Abs(otherX - x)), Math.Max(1, Math.Abs(otherY - y)));
            to.Add(new Cutout(from, from + size, color));
        }
    }
}
