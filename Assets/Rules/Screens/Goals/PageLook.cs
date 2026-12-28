using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// What the pages have in common: their texts and colours, the box with a frame, and writing with a font that may
    /// not be there.
    /// </summary>
    internal sealed class PageLook
    {
        public static readonly Vector4 CYAN = new Vector4(0f, 240f, 255f, 255f) / byte.MaxValue;
        public static readonly Vector4 BLACK = new Vector4(1f, 1f, 1f, 255f) / byte.MaxValue;

        private readonly IPanels panels;
        private readonly IGameTexts texts;

        public PageLook(IPainter painter, IPanels panels, IGameTexts texts)
        {
            Painter = painter;
            this.panels = panels;
            this.texts = texts;
        }

        public IPainter Painter { get; }

        /// <summary>The path of one of the pictures that the pages are made of.</summary>
        public static string PathOf(string picture) => $"graphics/interface/fatstat/{picture}.tga";

        public string Text(string name, params object[] values) => texts.Text(name, values);

        /// <summary>Adds a black box with a frame round it.</summary>
        /// <param name="title">What is written over the frame; null for nothing.</param>
        /// <param name="isLit">Whether it is that of what has the keys.</param>
        public void PaintBox(List<Cutout> to, Vector2 from, Vector2 size, string title, bool isLit)
        {
            to.Add(new Cutout(from, from + size, BLACK));
            panels.Panel(to, from, size, title, isLit);
        }

        /// <summary>Adds a text in the middle of a place, or nothing without the font.</summary>
        public void PaintMiddle(
            List<Cutout> to, string font, string text, Vector2 from, Vector2 size, in Vector4 color) =>
            Painter.Font(font)?.Middle(to, text, (int)from.X, (int)from.Y, (int)size.X, (int)size.Y, color);
    }
}
