using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Paints on one side of the screen. All places are from the upper left corner of the side. A font or a picture
    /// that is not there is left out.
    /// </summary>
    internal readonly struct SidePen
    {
        private const string ENDING = ".tga";

        private readonly IPainter painter;
        private readonly IPanels panels;
        private readonly List<Cutout> to;
        private readonly int left;
        private readonly int top;

        /// <param name="left">Where the side has its left side on the screen.</param>
        /// <param name="top">And its top.</param>
        public SidePen(IPainter painter, IPanels panels, List<Cutout> to, int left, int top)
        {
            this.painter = painter;
            this.panels = panels;
            this.to = to;
            this.left = left;
            this.top = top;
        }

        /// <summary>A rectangle of one colour.</summary>
        public void Fill(float x, float y, float width, float height, in Vector4 color)
        {
            Vector2 from = At(x, y);
            to.Add(new Cutout(from, from + new Vector2(width, height), color));
        }

        public void ThinFrame(int x, int y, int width, int height, bool isLit = false) =>
            panels.Panel(to, At(x, y), new Vector2(width, height), null, isLit);

        public void ThickFrame(int x, int y, int width, int height) =>
            panels.Panel(to, At(x, y), new Vector2(width, height), string.Empty);

        /// <summary>A picture of the shop's own folder, in its own size.</summary>
        /// <param name="name">Without its ending.</param>
        public void Picture(string name, int x, int y) =>
            painter.Picture(to, ShopPictures.SHOP + name + ENDING, At(x, y), null, ShopColors.WHITE);

        /// <summary>A picture of any path, stretched to a size.</summary>
        /// <returns>False when it is not there.</returns>
        public bool Stretch(string path, int x, int y, int width, int height) =>
            painter.Picture(to, path, At(x, y), new Vector2(width, height), ShopColors.WHITE);

        public void Write(IFont font, string text, int x, int y, in Vector4 color) =>
            font?.Line(to, text, left + x, top + y, color);

        /// <summary>Writes a text that ends at a place.</summary>
        public void WriteUpTo(IFont font, string text, int right, int y, in Vector4 color) =>
            font?.Line(to, text, left + right - font.Width(text), top + y, color);

        /// <summary>Writes a text that has its middle at a place.</summary>
        public void WriteAround(IFont font, string text, int middle, int y, in Vector4 color) =>
            font?.Line(to, text, left + middle - font.Width(text) / 2, top + y, color);

        /// <summary>Writes a text of several lines.</summary>
        /// <param name="last">The lowest top that a line may have.</param>
        public void Flow(IFont font, string text, int x, int y, int right, int last) =>
            font?.Flow(
                to, text, new TextRoom(left + x, left + right, left + x, top + y, top + last), ShopColors.WHITE);

        private Vector2 At(float x, float y) => new Vector2(left + x, top + y);
    }
}
