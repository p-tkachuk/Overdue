using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>Two bars alone, wherever they are wanted: health, and below it NRG with the shields over it.</summary>
    internal sealed class MemberGauges
    {
        // How far the second bar is below the first.
        private const float BELOW = 16f;

        private readonly MemberBars bars;
        private readonly IPanels panels;

        public MemberGauges(MemberBars bars, IPanels panels)
        {
            this.bars = bars;
            this.panels = panels;
        }

        /// <param name="member">Null for nobody: nothing is added.</param>
        public void Paint(List<Cutout> to, Vector2 from, Member member)
        {
            if (member == null)
            {
                return;
            }

            panels.Bar(to, from, bars.Health(member, BarFigures.Inside));

            Vector2 below = from + new Vector2(0f, BELOW);
            FigureBar nrg = bars.Nrg(member);
            panels.Bar(to, below, nrg);
            bars.PaintShieldsOver(to, below, nrg, member);
            panels.Bar(to, below, LabelsOf(member));
        }

        // The title and the figure alone, so that the shields do not hide them.
        private FigureBar LabelsOf(Member member)
        {
            FigureBar labels = bars.WithTitle(bars.Nrg(member));
            labels.Figures = BarFigures.Inside;
            labels.Mark = 0f;
            labels.HasFrame = false;
            labels.IsFilled = false;
            return labels;
        }
    }
}
