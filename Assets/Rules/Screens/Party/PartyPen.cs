using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Paints what the page is made of: pictures, boxes and texts. Without a font only the texts in it are missing.
    /// </summary>
    internal sealed class PartyPen
    {
        /// <summary>The fonts of the controls, of nearly all texts, and of the headline.</summary>
        public const string THIN = "_standardthin", SMALL = "_anox10", LARGE = "_main12";

        public static readonly Vector4 CYAN = new Vector4(0f, 240f, 255f, 255f) / 255f;
        public static readonly Vector4 WHITE = Vector4.One;

        private static readonly Vector4 BLACK = new Vector4(1f, 1f, 1f, 255f) / 255f;

        private readonly IPainter painter;
        private readonly IPanels panels;

        public PartyPen(IPainter painter, IPanels panels)
        {
            this.painter = painter;
            this.panels = panels;
        }

        /// <summary>How high a line of a font is; 0 when there is none.</summary>
        public int HeightOf(string font) => painter.Font(font)?.Height ?? 0;

        /// <summary>Adds a picture in its own size.</summary>
        public void Picture(List<Cutout> to, string picture, Vector2 from) =>
            painter.Picture(to, picture, from, null, WHITE);

        /// <summary>Adds a black rectangle and a frame with a title round it.</summary>
        public void Box(List<Cutout> to, Vector2 from, Vector2 size, string title, bool isLit = false)
        {
            to.Add(new Cutout(from, from + size, BLACK));
            panels.Panel(to, from, size, title, isLit);
        }

        public void Write(List<Cutout> to, string text, int left, int top, in Vector4 color) =>
            painter.Font(SMALL)?.Line(to, text, left, top, color);

        /// <summary>Writes as much of a text as there is room for.</summary>
        public void WriteWithin(List<Cutout> to, string text, int left, int top, int width, in Vector4 color) =>
            painter.Font(SMALL)?.Cut(to, text, left, top, width, color);

        /// <summary>Writes a text whose middle is at a place, both across and down.</summary>
        public void WriteAround(List<Cutout> to, string text, int middle, int middleDown, in Vector4 color)
        {
            IFont font = painter.Font(SMALL);
            font?.Line(to, text, middle - font.Width(text) / 2, middleDown - font.Height / 2, color);
        }

        /// <summary>Writes a headline that ends at a place.</summary>
        public void WriteHeadline(List<Cutout> to, string text, int right, int top, in Vector4 color)
        {
            IFont font = painter.Font(LARGE);
            font?.Line(to, text, right - font.Width(text), top, color);
        }
    }
}
