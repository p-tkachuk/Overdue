using System;
using Overdue.Chance;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Catches bugs for a box.</summary>
    internal sealed class BugCatcher
    {
        // Chance leads this far from the count at most, for a spread of 1.
        private const float FARTHEST = 1.4f;

        // No bug is caught with more nodes.
        private const int LARGEST = 6;

        // How often a bug of one size is drawn before a larger one is tried.
        private const int DRAWS = 20;

        private const int COUNT_OF_WILD = 2;

        private readonly NodeDraw nodes;
        private readonly Dice dice;

        public BugCatcher(NodeDraw nodes, Dice dice)
        {
            this.nodes = nodes;
            this.dice = dice;
        }

        /// <param name="kind">One that there is.</param>
        /// <returns>Whether a bug was caught.</returns>
        public bool Catch(BugBox box, int kind, int count, float spread)
        {
            if (!box.HasRoomFor(kind))
            {
                return false;
            }

            int size = kind == Bug.WILD ? COUNT_OF_WILD : Math.Min(count + Away(spread), LARGEST);
            for (; size > 0 && size <= LARGEST; size++)
            {
                for (int draw = 0; draw < DRAWS; draw++)
                {
                    var bug = new Bug(kind, nodes.Draw(size));
                    if (!box.Has(bug))
                    {
                        box.Add(bug);
                        return true;
                    }
                }
            }

            return false;
        }

        // How many nodes more or less than asked for.
        private int Away(float spread) => (int)((dice.Share() * 2 - 1) * FARTHEST * spread);
    }
}
