using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Finds ways through the nets of a level.</summary>
    internal sealed class Nets
    {
        // A net that is laid for the leader goes on so many times the width of his box around him and his goal.
        private const float WIDTHS_AROUND = 6f;

        private readonly ISpace space;
        private readonly List<Net> nets;

        /// <summary>Looks where the nets lie, and at none of their cells.</summary>
        public Nets(Level level)
        {
            space = level.Space;
            nets = level.Entities.Where(entity => WalkWords.IsA(entity, NetShape.CLASS))
                .Select(entity => new Net(NetShape.Of(entity), level.Space)).ToList();
        }

        /// <summary>
        /// A way through the first net that has both places; null when there is none in it, and without a net.
        /// </summary>
        /// <param name="leastCell">A net whose cells are shorter does not count.</param>
        public Way Find(Vector3 from, Vector3 to, float leastCell)
        {
            foreach (Net net in nets)
            {
                if (net.CellLength >= leastCell && net.Has(from) && net.Has(to))
                {
                    return WaySearch.Find(net, from, to);
                }
            }

            return null;
        }

        /// <summary>A way from where somebody stands through a net that is laid for this once.</summary>
        public Way FindThroughNew(Entity who, Vector3 to)
        {
            float around = WidthOf(who) * WIDTHS_AROUND;
            return WaySearch.Find(new Net(NetShape.Around(who.Place, to, around), space), who.Place, to);
        }

        /// <summary>How wide somebody's box is.</summary>
        public static float WidthOf(Entity who) => who.Highest.X - who.Lowest.X;
    }
}
