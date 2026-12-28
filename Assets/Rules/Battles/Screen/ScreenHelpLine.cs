using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// The line at the foot of the screen, with help for the player's choice or else the news. What passes of the news
    /// is written over whatever the line says.
    /// </summary>
    internal sealed class ScreenHelpLine
    {
        private const string FONT = "_anox10";
        private const int LEFT = 6, TOP = 461, HEIGHT = 19;

        private readonly ScreenNews news;
        private readonly IPainter painter;
        private readonly IPanels panels;

        public ScreenHelpLine(ScreenNews news, IPainter painter, IPanels panels)
        {
            this.news = news;
            this.painter = painter;
            this.panels = panels;
        }

        /// <param name="help">Empty for none.</param>
        public void Paint(List<Cutout> to, string help)
        {
            if (string.IsNullOrEmpty(help))
            {
                panels.HelpLine(to, FONT, news.Standing, PlaqueColor.WHITE);
            }
            else
            {
                panels.HelpLine(to, FONT, help, PlaqueColor.YELLOW);
            }

            PaintPassing(to);
        }

        /// <summary>
        /// Adds only what passes, without the line, as long as its second lasts. There may be no frames meanwhile.
        /// </summary>
        public void PaintRest(List<Cutout> to)
        {
            if (!news.IsPassingOver)
            {
                PaintPassing(to);
            }
        }

        private void PaintPassing(List<Cutout> to)
        {
            IFont font = news.Passing == null ? null : painter.Font(FONT);
            font?.Line(to, news.Passing, LEFT, TOP + (HEIGHT - font.Height) / 2, PlaqueColor.WHITE);
        }
    }
}
