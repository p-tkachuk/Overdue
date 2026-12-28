using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The box with the rows of a member's figures, beside those with something else on. It leaves the place of the
    /// shields free.
    /// </summary>
    internal sealed class FigureSheet
    {
        private const int LEFT = 455, LEVEL_TOP = 167, HEALTH_TOP = 188, NRG_TOP = 204;

        // The value of a full bar in the rows that have words, and how many words there are.
        private const float MOST = 100f;
        private const int GRADES = 6;

        private static readonly Vector2 FROM = new Vector2(355f, 160f), SIZE = new Vector2(275f, 290f);

        private readonly ShownMember shown;
        private readonly RowNumbersReader reader;
        private readonly IMembers members;
        private readonly MemberBars bars;
        private readonly SheetPen pen;
        private readonly IPanels panels;
        private readonly IGameTexts texts;

        // From the worst to the best. Made when they are needed first.
        private IReadOnlyList<string> grades;

        public FigureSheet(
            ShownMember shown, RowNumbersReader reader, IMembers members, MemberBars bars, SheetPen pen,
            IPanels panels, IGameTexts texts)
        {
            this.shown = shown;
            this.reader = reader;
            this.members = members;
            this.bars = bars;
            this.pen = pen;
            this.panels = panels;
            this.texts = texts;
        }

        /// <summary>Adds all of it; nothing while nobody is shown.</summary>
        public void Paint(List<Cutout> to)
        {
            Member member = shown.Member;
            if (member == null)
            {
                return;
            }

            // What is compared is there at once, but for the two that say how much is left.
            float grown = shown.Grown;
            bool isCompared = shown.IsCompared;
            float grownRow = isCompared ? 1f : grown;

            pen.Box(to, FROM, SIZE, texts.Text("EquipLevel", member.Name, member.Level));
            PaintLevel(to, member, grownRow);
            PaintHealth(to, member, grown);
            PaintNrg(to, isCompared ? shown.Other : member, grown);
            PaintGraded(to, member, isCompared, grownRow);
        }

        private static Vector2 At(int top) => new Vector2(LEFT, top);

        // How much experience is missing to the next level.
        private void PaintLevel(List<Cutout> to, Member member, float grown)
        {
            int begin = members.ExperienceAt(member.Level);
            int gained = member.Experience - begin;
            panels.Bar(to, At(LEVEL_TOP), new FigureBar
            {
                Title = texts.Text("LevelUp"),
                TitleColor = SheetColors.GREY,
                Value = gained,
                Before = gained,
                Most = members.ExperienceAt(member.Level + 1) - begin,
                Mark = gained,
                Colors = BarColors.ByValue,
                Figures = BarFigures.Missing,
                Grown = grown,
            });
        }

        private void PaintHealth(List<Cutout> to, Member member, float grown)
        {
            FigureBar health = bars.Health(member, BarFigures.Both);
            health.Grown = grown;
            panels.Bar(to, At(HEALTH_TOP), health);
        }

        private void PaintNrg(List<Cutout> to, Member member, float grown)
        {
            FigureBar nrg = bars.WithTitle(bars.Nrg(member));
            nrg.Figures = BarFigures.Both;
            nrg.Word = nrg.Most == MemberBars.NONE ? MemberBars.NO_FIGURES : null;
            nrg.Grown = grown;
            panels.Bar(to, At(NRG_TOP), nrg);
            if (grown >= 1f)
            {
                bars.PaintOverNrg(to, At(NRG_TOP), nrg, shown.Story, member);
            }
        }

        private void PaintGraded(List<Cutout> to, Member member, bool isCompared, float grown)
        {
            grades ??= Enumerable.Range(0, GRADES).Select(grade => texts.Text("Grade" + grade)).ToArray();
            RowNumbers his = reader.Read(member);
            RowNumbers now = isCompared ? reader.Read(shown.Other)
                : shown.Other != null ? his.With(reader.ReadDevice(shown.Other)) : his;

            for (int at = 0; at < FigureRows.ALL.Count; at++)
            {
                FigureRowLook look = FigureRows.ALL[at];
                bool goesByGear = look.Row >= FigureRow.Beefiness;
                float before = his.Of(look.Row), value = goesByGear ? now.Of(look.Row) : before;
                bool isMissing =
                    look.Row >= FigureRow.Weapon && before == MemberBars.NONE && value == MemberBars.NONE;
                panels.Bar(to, At(look.Top), new FigureBar
                {
                    Title = texts.Text(look.Title),
                    TitleColor = look.Color,
                    Value = value,
                    Before = before,
                    Most = MOST,
                    Mark = his.MarkOf(look.Row),
                    Colors = BarColors.ByValue,
                    Grades = isMissing ? null : grades,
                    Word = isMissing ? MemberBars.NO_FIGURES : null,
                    Figures = BarFigures.Both,
                    HasArrows = isCompared && goesByGear,
                    IsUnknown = look.KnownBy != null && !(shown.Story.Variables.Number(look.KnownBy) > 0.0),
                    Grown = grown,
                });
            }
        }
    }
}
