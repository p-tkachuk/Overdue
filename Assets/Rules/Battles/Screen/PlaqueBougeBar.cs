using System.Linq;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// The bar of somebody's bouge: how much of it pays for a skill, where each skill begins to be paid, and what a
    /// choice would take.
    /// </summary>
    internal sealed class PlaqueBougeBar
    {
        private const string COST_KEY = "bouge_cost";

        private readonly PlaqueShade filled = new PlaqueShade(0x000000, 0x0000CC, 0x000060, 0x000000);
        private readonly PlaqueShade paying = new PlaqueShade(0x2020A0, 0x6060FF, 0x2020A0, 0x101060);
        private readonly PlaqueShade tick = new PlaqueShade(0x404040, 0xFFFFFF, 0xC0C0C0, 0x404040);
        private readonly PlaqueShade dimTick = new PlaqueShade(0x000000, 0x808080, 0x404040, 0x000000);

        private readonly Fighter who;
        private readonly int[] skillCosts;

        /// <param name="records">For what each of his skills costs. Those that he learns later are not known.</param>
        public PlaqueBougeBar(Fighter who, IGameRecords records)
        {
            this.who = who;
            skillCosts = who.Member.Skills.Select(one => records.Find(one)?.Whole(COST_KEY) ?? 0).ToArray();
        }

        /// <summary>Whether what is shown pays for any skill that costs something.</summary>
        public bool CanPay(float shown) => Payable(shown) > 0;

        /// <param name="shown">The bouge that the bar shows.</param>
        /// <param name="cost">What a choice for him would cost; all 0 for none.</param>
        public void Paint(in PlaqueBarPen pen, float shown, ChoiceCost cost)
        {
            pen.Ground();
            float most = who.Member.MostBouge;
            if (skillCosts.Length == 0 || most <= 0f)
            {
                return;
            }

            int end = PlaqueBarPen.Pixels(shown, most), payable = PlaqueBarPen.Pixels(Payable(shown), most);
            PaintFilled(pen, end, filled);
            PaintFilled(pen, payable, paying);
            int taken = PlaqueBarPen.Pixels(cost.Bouge, most);
            if (cost.Bouge != 0)
            {
                pen.Strip(end - 1 - taken, taken, PlaqueShade.RED);
            }

            int now = PlaqueBarPen.Pixels(who.Member.Bouge, most);
            if (now < end)
            {
                pen.Lines(now, end - now, PlaqueColor.BLACK, PlaqueColor.BLACK);
            }

            PaintTicks(pen, payable, most);
            if (cost.Bouge != 0)
            {
                PaintFrame(pen, end, taken);
            }
        }

        private static void PaintFilled(in PlaqueBarPen pen, int end, in PlaqueShade shade)
        {
            if (end > 2)
            {
                pen.Strip(1, end - 2, shade);
            }
        }

        // One round all that is shown would begin before the bar, and is a pixel shorter for that.
        private static void PaintFrame(in PlaqueBarPen pen, int end, int taken)
        {
            if (taken == end)
            {
                pen.Frame(0, taken - 1);
            }
            else
            {
                pen.Frame(end - 1 - taken, taken);
            }
        }

        private void PaintTicks(in PlaqueBarPen pen, int payable, float most)
        {
            foreach (int cost in skillCosts)
            {
                int at = PlaqueBarPen.Pixels(cost, most);
                if (at > 0 && at < PlaqueBarPen.LENGTH)
                {
                    pen.Strip(at - 1, 1, at > payable ? dimTick : tick);
                }
            }
        }

        // The cost of the dearest skill that can be paid; 0 for none.
        private int Payable(float shown)
        {
            int whole = (int)shown, highest = 0;
            foreach (int cost in skillCosts)
            {
                if (cost <= whole && cost > highest)
                {
                    highest = cost;
                }
            }

            return highest;
        }
    }
}
