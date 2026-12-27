using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Painting
{
    /// <summary>Paints what the screens of menus, shops and battles have beside controls.</summary>
    public sealed class Panels : IPanels
    {
        private const string TITLE_FONT = "_anox10";

        // How far the title stands to the right of the box when it is not in the middle, and how far its own middle is
        // above it.
        private const int TITLE_RIGHT = 2;
        private const int TITLE_ABOVE = 8;

        private readonly IPainter painter;
        private readonly FigureBarPainter bars;
        private readonly ColumnPainter columns;
        private readonly HelpLinePainter help;

        /// <param name="clock">Moves what moves in the columns.</param>
        public Panels(IPainter painter, Clock clock)
        {
            this.painter = painter;
            bars = new FigureBarPainter(painter);
            columns = new ColumnPainter(painter, clock);
            help = new HelpLinePainter(painter);
        }

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false)
        {
            painter.Frame(to, PanelLook.FrameOf(isLit, title != null), from, size);
            if (title != null && painter.Font(TITLE_FONT) is IFont font)
            {
                int right = isCentered ? (int)(size.X / 2f) - font.Width(title) / 2 : TITLE_RIGHT;
                int top = (int)from.Y - TITLE_ABOVE - font.Height / 2;
                font.Line(to, title, (int)from.X + right, top, Vector4.One);
            }
        }

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) =>
            bars.Paint(to, (int)from.X, (int)from.Y, bar);

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) =>
            columns.Paint(to, column, hasPicture);

        public void ColumnName(List<Cutout> to, PanelColumn column) => columns.PaintName(to, column);

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            help.Paint(to, font, text, color);
    }
}
