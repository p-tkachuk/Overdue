using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// Paints the pages behind a battle: the head, the panel with the text, and a plate for each member.
    /// </summary>
    internal sealed class ResultPainter
    {
        private const string HEAD_FONT = "shopbig";

        private const int LEFT = 50;

        // The head and the panel are put together alike: an end, tiles, and the end again.
        private const int END_WIDTH = 128, TILE_WIDTH = 64, TILES = 4;

        private const int HEAD_TOP = 5, HEAD_TEXT_LEFT = 220, HEAD_TEXT_TOP = 27;

        private const int PANEL_TOP = 350, PANEL_TOP_AT_FIRST = 500;
        private const int HEADING_LEFT = 129, HEADING_TOP = 15, LINES_LEFT = 137, LINES_TOP = 31;

        // How far a line is below the one before, besides the height of the font.
        private const int BETWEEN_LINES = 1;

        private const int PLATES_LEFT = 75, PLATES_LEFT_AT_FIRST = 650;
        private const int BETWEEN_PLATES = 45, BETWEEN_PLATES_AT_FIRST = 128;

        private static readonly Vector4 BLACK = new Vector4(0f, 0f, 0f, 1f);

        private readonly IPainter painter;
        private readonly IGameTexts texts;
        private readonly ResultPlate plate;

        // What stands on the head.
        private string title;

        public ResultPainter(IPainter painter, IGameTexts texts)
        {
            this.painter = painter;
            this.texts = texts;
            plate = new ResultPlate(painter, texts);
        }

        /// <summary>The pages are opened. It asks for the texts that are the same on all of them.</summary>
        public void Open()
        {
            title = texts.Text("BattleBooty");
            plate.Open();
        }

        /// <param name="sinceOpen">The seconds since the pages were opened.</param>
        /// <param name="sincePage">Those since this one came up.</param>
        public void Paint(
            List<Cutout> to, IReadOnlyList<ResultMember> members, ResultPage page, double sinceOpen, double sincePage)
        {
            to.Add(Cutout.OverAll(BLACK));
            PaintRow(to, ResultLook.HEAD_END, ResultLook.HEAD_TILE, HEAD_TOP, title);
            int panelTop = ResultFade.Slide(PANEL_TOP_AT_FIRST, PANEL_TOP, sinceOpen);
            PaintRow(to, ResultLook.PANEL_END, ResultLook.PANEL_TILE, panelTop, null);

            int left = ResultFade.Slide(PLATES_LEFT_AT_FIRST, PLATES_LEFT, sinceOpen);
            int step = ResultFade.Slide(BETWEEN_PLATES_AT_FIRST, BETWEEN_PLATES, sinceOpen) + ResultPlate.WIDTH;
            int first = to.Count;
            for (int at = 0; at < members.Count; at++)
            {
                plate.Paint(to, members[at], left + step * at, sinceOpen);
            }

            // They slide in from beside the game's screen, where a wide window shows them on the black.
            Cutout.Free(to, first);

            IFont font = painter.Font(ResultLook.FONT);
            if (font != null)
            {
                // Over itself for each of them, so that it is there sooner and looks bolder.
                var color = new Vector4(Vector3.One, ResultFade.Come(sincePage));
                for (int time = 0; time < members.Count; time++)
                {
                    PaintPage(to, font, page, panelTop, color);
                }
            }
        }

        private static void PaintPage(List<Cutout> to, IFont font, ResultPage page, int panelTop, in Vector4 color)
        {
            if (page.Heading != null)
            {
                font.Line(
                    to, page.Heading, LEFT + HEADING_LEFT, panelTop + HEADING_TOP, ResultLook.YELLOW);
            }

            int top = panelTop + LINES_TOP;
            foreach (string line in page.Lines)
            {
                font.Line(to, line, LEFT + LINES_LEFT, top, color);
                top += font.Height + BETWEEN_LINES;
            }
        }

        /// <param name="text">What stands on it, under its right end; null for nothing.</param>
        private void PaintRow(List<Cutout> to, string end, string tile, int top, string text)
        {
            painter.Picture(to, end, new Vector2(LEFT, top), null, Vector4.One);
            int left = LEFT + END_WIDTH;
            for (int number = 0; number < TILES; number++)
            {
                painter.Picture(to, tile, new Vector2(left, top), null, Vector4.One);
                left += TILE_WIDTH;
            }

            if (text != null)
            {
                painter.Font(HEAD_FONT)?.Line(to, text, HEAD_TEXT_LEFT, HEAD_TEXT_TOP, Vector4.One);
            }

            if (painter.Picture(to, end, new Vector2(left, top), null, Vector4.One))
            {
                to[to.Count - 1] = Mirror(to[to.Count - 1]);
            }
        }

        /// <summary>The same from left to right.</summary>
        private static Cutout Mirror(in Cutout one) => new Cutout(
            one.Picture, one.First, one.Second, one.Third, one.Fourth, new Vector2(one.PartTo.X, one.PartFrom.Y),
            new Vector2(one.PartFrom.X, one.PartTo.Y), one.IsFree, one.Played);
    }
}
