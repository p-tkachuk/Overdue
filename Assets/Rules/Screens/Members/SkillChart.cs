using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// A member's battle skills by what they cost: one bar for all, on which a sweep goes from nothing to the dearest,
    /// and the names beside it, each of which lights up when the sweep has come to its cost.
    /// </summary>
    internal sealed class SkillChart
    {
        private const string COST = "bouge_cost", NO_SKILL = "--";
        private const double SWEEP_SECONDS = 2.0;
        private const int PLACES = 4;

        private const int BAR_LEFT = 371, BAR_TOP = 120, BAR_WIDTH = 90;
        private const int NAME_LEFT = 505, NAME_TOP = 60, NAME_WIDTH = 125, NAME_GAP = 2;

        private static readonly Vector2 BAR = new Vector2(BAR_LEFT, BAR_TOP);

        private static readonly BarShade SWEEP = new BarShade(
            SheetColors.Of(16f, 16f, 96f), SheetColors.Of(32f, 32f, 160f), SheetColors.Of(96f, 96f, 255f));

        private static readonly BarShade PIECE = new BarShade(
            SheetColors.Of(0f, 0f, 0f), SheetColors.Of(0f, 0f, 96f), SheetColors.Of(0f, 0f, 204f));

        private readonly IPanels panels;
        private readonly IGameRecords records;
        private readonly SheetPen pen;
        private readonly SkillLines lines;

        // Those of the member that is painted, the cheapest first. Filled anew each time.
        private readonly List<PricedSkill> skills = new List<PricedSkill>();

        public SkillChart(IPanels panels, IGameRecords records, SheetPen pen)
        {
            this.panels = panels;
            this.records = records;
            this.pen = pen;
            lines = new SkillLines(pen);
        }

        /// <summary>Adds the chart of a member who has skills.</summary>
        /// <param name="seconds">Since the sweep began.</param>
        public void Paint(List<Cutout> to, Member member, double seconds)
        {
            Read(member);
            int most = skills[skills.Count - 1].Cost;
            int sweep = (int)(most * Math.Min(1.0, seconds / SWEEP_SECONDS));
            panels.Bar(to, BAR, new FigureBar { Value = sweep, Before = sweep, Most = most, Shade = SWEEP });

            int height = pen.Height;
            for (int place = 0; place < PLACES; place++)
            {
                int top = NAME_TOP + place * (height + NAME_GAP);
                if (place >= skills.Count)
                {
                    pen.Write(to, NO_SKILL, NAME_LEFT, top, SheetColors.DULL);
                    continue;
                }

                PricedSkill skill = skills[place];
                bool isReached = sweep >= skill.Cost;
                Vector4 color = isReached ? SheetColors.WHITE : SheetColors.DULL;
                PaintPiece(to, place, sweep, most, isReached);
                lines.Paint(to, PlaceOf(skill.Cost, most), skills.Count - place, top, height, color);
                pen.WriteWithin(to, skill.Name, NAME_LEFT, top, NAME_WIDTH, color);
            }
        }

        // Where a cost is on the bar, to the nearest whole place. Without any cost all is at its left end.
        private static int PlaceOf(int cost, int most) =>
            BAR_LEFT + (most > 0 ? (int)((double)cost * BAR_WIDTH / most + 0.5) : 0);

        // The piece of the bar between a skill and the one before it, up to the sweep, and the mark at its cost.
        private void PaintPiece(List<Cutout> to, int place, int sweep, int most, bool isReached) =>
            panels.Bar(to, BAR, new FigureBar
            {
                Value = sweep,
                Before = place == 0 ? 0f : skills[place - 1].Cost + 1f,
                Most = most,
                Mark = skills[place].Cost,
                Shade = PIECE,
                IsFromBefore = true,
                IsFilled = !isReached,
                HasFrame = false,
            });

        private void Read(Member member)
        {
            skills.Clear();
            for (int at = 0; at < member.Skills.Count; at++)
            {
                string name = member.Skills[at];
                skills.Add(new PricedSkill(name, records.Find(name)?.Whole(COST) ?? 0));
            }

            skills.Sort((one, other) => one.Cost.CompareTo(other.Cost));
        }

        private readonly struct PricedSkill
        {
            public PricedSkill(string name, int cost)
            {
                Name = name;
                Cost = cost;
            }

            public string Name { get; }

            public int Cost { get; }
        }
    }
}
