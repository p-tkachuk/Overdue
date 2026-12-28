using System.Collections.Generic;
using System.Numerics;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The bands between the nodes of the device, which show the bug in the slot that the player watches.
    /// </summary>
    internal sealed class NodeLines
    {
        private const int HALF_WIDTH = 14;

        // From the corner of a node.
        private static readonly Vector2 MIDDLE = new Vector2(14f, 14f);

        private readonly LineOrder order;
        private readonly LineGlow glow;

        public NodeLines(LineOrder order, LineGlow glow)
        {
            this.order = order;
            this.glow = glow;
        }

        /// <param name="inside">What is inside the device on the bench.</param>
        public void Paint(List<Cutout> to, IBench bench, Device inside)
        {
            if (!(bench.Watched is Seat watched))
            {
                return;
            }

            foreach (BugLine line in order.Of(inside.At(watched).Value))
            {
                Band.Add(
                    to, MiddleOf(bench, line.From), MiddleOf(bench, line.To), HALF_WIDTH, ColorOf(line.From),
                    ColorOf(line.To));
            }
        }

        private static Vector2 MiddleOf(IBench bench, int node) =>
            bench.CornerOf(BenchSpot.On(Seat.OnNode(node))) + MIDDLE;

        private Vector4 ColorOf(int node) => BenchColors.With(BenchColors.OfNode(node), glow.Alpha);
    }
}
