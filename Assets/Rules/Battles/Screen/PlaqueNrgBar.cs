using System;

namespace Overdue.Battles
{
    /// <summary>The bar of somebody's NRG, with what a choice would take of it.</summary>
    internal sealed class PlaqueNrgBar
    {
        private readonly Fighter who;
        private readonly PlaqueRunningValue shown;

        public PlaqueNrgBar(Fighter who)
        {
            this.who = who;
            shown = new PlaqueRunningValue(who.Member.Nrg);
        }

        public void Run(float seconds) => shown.Run(who.ToldNrg, who.Member.MostNrg, seconds);

        /// <param name="cost">What a choice for him would cost; all 0 for none.</param>
        public void Paint(in PlaqueBarPen pen, ChoiceCost cost)
        {
            pen.Ground();
            float most = who.Member.MostNrg;
            if (most <= 0f)
            {
                return;
            }

            int end = PlaqueBarPen.Pixels(shown.Value, most);
            if (shown.Value > 0f)
            {
                pen.Strip(1, end - 2, PlaqueShade.GREEN);
            }

            if (cost.Nrg != 0)
            {
                int chosen = CostPixels(cost.Nrg, most, end), highest = CostPixels(cost.MostNrg, most, end);
                pen.Strip(end - 1 - chosen, chosen, PlaqueShade.RED);
                pen.Frame(end - 1 - highest, highest);
            }
        }

        // Never more than is shown.
        private static int CostPixels(int cost, float most, int end) =>
            Math.Min(PlaqueBarPen.Pixels(Math.Min(cost, most), most), end - 1);
    }
}
