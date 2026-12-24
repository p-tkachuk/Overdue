using System;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// Finds the leaves that a box touches, one after the other. Some that it just misses can be among them. It is used
    /// again for one box after the other, and makes no garbage.
    /// </summary>
    internal sealed class LeavesInBox
    {
        private readonly SpaceTree tree;

        // The nodes, and the leaves below zero, that are still to be looked at.
        private readonly int[] ahead;
        private int count;

        // The middle of the box, and how far it reaches from there.
        private double x;
        private double y;
        private double z;
        private double reachX;
        private double reachY;
        private double reachZ;

        public LeavesInBox(SpaceTree tree)
        {
            this.tree = tree;

            // On each step down one of two children is left for later.
            ahead = new int[tree.Depth + 1];
        }

        /// <summary>Begins with another box.</summary>
        public void Begin(Vector3 lowest, Vector3 highest)
        {
            x = ((double)lowest.X + highest.X) / 2;
            y = ((double)lowest.Y + highest.Y) / 2;
            z = ((double)lowest.Z + highest.Z) / 2;
            reachX = Math.Abs(highest.X - x);
            reachY = Math.Abs(highest.Y - y);
            reachZ = Math.Abs(highest.Z - z);
            count = 0;
            if (!tree.IsEmpty)
            {
                ahead[count++] = 0;
            }
        }

        /// <returns>Whether there was one more.</returns>
        public bool TryNext(out int leaf)
        {
            while (count > 0)
            {
                int next = ahead[--count];
                if (next < 0)
                {
                    leaf = -1 - next;
                    return true;
                }

                ref readonly FileNode node = ref tree.Node(next, out FilePlane plane);
                double middle = x * plane.Normal.X + y * plane.Normal.Y + z * plane.Normal.Z - plane.Distance;
                double reach = reachX * Math.Abs(plane.Normal.X) + reachY * Math.Abs(plane.Normal.Y)
                    + reachZ * Math.Abs(plane.Normal.Z);

                // Written so that a box with numbers that are none touches everything.
                if (!(middle - reach > 0))
                {
                    ahead[count++] = node.Back;
                }

                if (!(middle + reach < 0))
                {
                    ahead[count++] = node.Front;
                }
            }

            leaf = 0;
            return false;
        }
    }
}
