using System;
using Overdue.Chance;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Draws nodes for bugs that are caught or grow.</summary>
    internal sealed class NodeDraw
    {
        /// <summary>How many nodes stand round the white one.</summary>
        private const int OUTER = Bug.NODES - 1;

        private const int FARTHEST = OUTER / 2;

        private readonly Dice dice;

        public NodeDraw(Dice dice)
        {
            this.dice = dice;
        }

        /// <summary>Draws all nodes of a bug.</summary>
        /// <param name="count">How many it has, with the white one.</param>
        public Nodes Draw(int count)
        {
            Nodes nodes = Nodes.White;
            for (int more = 1; more < count; more++)
            {
                nodes |= DrawOne(node => (nodes & node) == 0);
            }

            return nodes;
        }

        /// <summary>
        /// Draws one of the nodes round the white one. When it cannot be had it is the nearest that can.
        /// </summary>
        /// <returns><see cref="Nodes.None"/> when none can be had.</returns>
        public Nodes DrawOne(Predicate<Nodes> canBeHad)
        {
            int drawn = dice.Below(OUTER);
            for (int distance = 0; distance <= FARTHEST; distance++)
            {
                Nodes one = Outer(drawn + distance);
                Nodes other = Outer(drawn - distance + OUTER);
                if (canBeHad(one) && canBeHad(other))
                {
                    return dice.Below(2) == 0 ? one : other;
                }

                if (canBeHad(one) || canBeHad(other))
                {
                    return canBeHad(one) ? one : other;
                }
            }

            return Nodes.None;
        }

        // Counted round from red with 0, and on beyond purple.
        private static Nodes Outer(int place) => (Nodes)((int)Nodes.Red << (place % OUTER));
    }
}
