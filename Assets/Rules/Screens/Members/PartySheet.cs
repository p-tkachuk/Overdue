using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The box with a row for each who is in the party or has been: name, level, health and NRG. It has a row for each
    /// place that is still free, too.
    /// </summary>
    internal sealed class PartySheet
    {
        private const int ROWS = 7, FIRST_TOP = 45, ROW_HEIGHT = 59;

        // The second line of a row, with the level and the NRG.
        private const int SECOND_LINE = 16;

        private const int TEXT_RIGHT = 445, BAR_LEFT = 515;
        private const string UNKNOWN_NAME = "???";

        private static readonly Vector2 FROM = new Vector2(355f, 40f), SIZE = new Vector2(275f, 410f);

        private readonly MemberBars bars;
        private readonly SheetPen pen;
        private readonly IPanels panels;
        private readonly IGameTexts texts;

        public PartySheet(MemberBars bars, SheetPen pen, IPanels panels, IGameTexts texts)
        {
            this.bars = bars;
            this.pen = pen;
            this.panels = panels;
            this.texts = texts;
        }

        public void Paint(List<Cutout> to, Story story)
        {
            pen.Box(to, FROM, SIZE, texts.Text("PartyOverview"));

            Party party = story.Party;
            int row = 0;
            if (party.Leader != null)
            {
                PaintRow(to, row++, story, party.Leader, SheetColors.WHITE);
            }

            for (int at = 0; at < party.Members.Count && row < ROWS; at++)
            {
                if (party.Members[at] != party.Leader)
                {
                    PaintRow(to, row++, story, party.Members[at], SheetColors.WHITE);
                }
            }

            for (int at = 0; at < party.Others.Count && row < ROWS; at++)
            {
                PaintRow(to, row++, story, party.Others[at], SheetColors.AWAY);
            }

            while (row < ROWS)
            {
                PaintFreeRow(to, row++);
            }
        }

        private static int TopOf(int row) => FIRST_TOP + ROW_HEIGHT * row;

        private void PaintRow(List<Cutout> to, int row, Story story, Member member, in Vector4 color)
        {
            int top = TopOf(row);
            pen.WriteUpTo(to, member.Name, TEXT_RIGHT, top, color);
            pen.WriteUpTo(to, texts.Text("BootyLevel", member.Level), TEXT_RIGHT, top + SECOND_LINE, color);
            panels.Bar(to, new Vector2(BAR_LEFT, top), bars.Health(member, BarFigures.Inside));

            var below = new Vector2(BAR_LEFT, top + SECOND_LINE);
            FigureBar nrg = bars.WithTitle(bars.Nrg(member));
            panels.Bar(to, below, nrg);
            bars.PaintOverNrg(to, below, nrg, story, member);
        }

        private void PaintFreeRow(List<Cutout> to, int row)
        {
            int top = TopOf(row);
            pen.WriteUpTo(to, UNKNOWN_NAME, TEXT_RIGHT, top, SheetColors.NOBODY);
            pen.WriteUpTo(to, texts.Text("LevelUnknown"), TEXT_RIGHT, top + SECOND_LINE, SheetColors.NOBODY);
            PaintEmpty(to, top, "Health");
            PaintEmpty(to, top + SECOND_LINE, "Nrg");
        }

        private void PaintEmpty(List<Cutout> to, int top, string title) =>
            panels.Bar(to, new Vector2(BAR_LEFT, top), new FigureBar
            {
                Title = texts.Text(title),
                TitleColor = SheetColors.GREY,
                Value = MemberBars.NONE,
                Before = MemberBars.NONE,
                Most = MemberBars.NONE,
                Shade = SheetColors.NONE,
                Figures = BarFigures.Inside,
            });
    }
}
