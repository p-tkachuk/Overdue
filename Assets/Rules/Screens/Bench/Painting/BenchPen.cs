using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Paints what all of the bench is made of: pictures, boxes with a title, and texts. Without a font nothing is
    /// written in it.
    /// </summary>
    internal sealed class BenchPen
    {
        /// <summary>The font of nearly all texts.</summary>
        public const string FONT = "_anox10";

        // How far the value of a figure is behind the end of its label.
        private const int VALUE_GAP = 3;

        private readonly IPainter painter;
        private readonly IPanels panels;

        public BenchPen(IPainter painter, IPanels panels)
        {
            this.painter = painter;
            this.panels = panels;
        }

        /// <summary>How high a line of <see cref="FONT"/> is; 0 without it.</summary>
        public int Height => painter.Font(FONT)?.Height ?? 0;

        /// <summary>Adds a picture in its own size.</summary>
        public void Picture(List<Cutout> to, string picture, Vector2 from, in Vector4 color) =>
            painter.Picture(to, picture, from, null, color);

        /// <summary>Adds a black rectangle and a frame with a title round it.</summary>
        public void Box(List<Cutout> to, Vector2 from, Vector2 size, string title)
        {
            to.Add(new Cutout(from, from + size, BenchColors.BLACK));
            panels.Panel(to, from, size, title);
        }

        public void Write(List<Cutout> to, string text, int left, int top, in Vector4 color) =>
            painter.Font(FONT)?.Line(to, text, left, top, color);

        /// <summary>Writes a text whose middle is at a place.</summary>
        public void WriteAround(
            List<Cutout> to, string text, int middle, int top, in Vector4 color, string font = FONT)
        {
            IFont letters = painter.Font(font);
            letters?.Line(to, text, middle - letters.Width(text) / 2, top, color);
        }

        /// <summary>Writes a text that ends at a place, however far to the left it begins.</summary>
        public void WriteUpTo(List<Cutout> to, string text, int right, int top, in Vector4 color, string font = FONT)
        {
            IFont letters = painter.Font(font);
            letters?.Line(to, text, right - letters.Width(text), top, color);
        }

        /// <summary>Writes a label that ends at a place, and its value behind it.</summary>
        /// <param name="color">That of the value.</param>
        public void WriteFigure(List<Cutout> to, string label, string value, int right, int top, in Vector4 color)
        {
            WriteUpTo(to, label, right, top, BenchColors.CYAN);
            Write(to, value, right + VALUE_GAP, top, color);
        }
    }
}
