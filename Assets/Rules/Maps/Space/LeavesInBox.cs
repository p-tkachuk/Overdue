using System;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// Finds the leaves that a box touches, one after the other, those in front of each plane first. Some that it just
    /// misses can be among them. A box that only touches a plane is on one side of it, as the game has it. It is used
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

        /// <summary>
        /// Begins with the first node on the way down whose plane goes through a box, and so with all leaves below
        /// it, also those that the box does not touch. A box that no plane goes through has its one leaf.
        /// </summary>
        public void BeginBelowSplit(Vector3 lowest, Vector3 highest)
        {
            Begin(lowest, highest);
            while (count > 0 && ahead[0] >= 0)
            {
                ref readonly FileNode node = ref tree.Node(ahead[0], out FilePlane plane);
                FindSides(plane, out bool isBehind, out bool isBefore);
                if (isBehind && isBefore)
                {
                    break;
                }

                ahead[0] = isBehind ? node.Back : node.Front;
            }

            // With numbers that are none, every plane goes through it.
            x = y = z = reachX = reachY = reachZ = double.NaN;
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
                FindSides(plane, out bool isBehind, out bool isBefore);
                if (isBehind)
                {
                    ahead[count++] = node.Back;
                }

                if (isBefore)
                {
                    ahead[count++] = node.Front;
                }
            }

            leaf = 0;
            return false;
        }

        // On which sides of a plane the box is. One that ends on a plane is not behind it. One that begins on it is not
        // in front of it if the plane lies along two axes, and is so with any other plane. Written so that a box with
        // numbers that are none is on both sides of every plane.
        private void FindSides(in FilePlane plane, out bool isBehind, out bool isBefore)
        {
            Vector3 normal = plane.Normal;
            double middle = x * normal.X + y * normal.Y + z * normal.Z - plane.Distance;
            double reach = reachX * Math.Abs(normal.X) + reachY * Math.Abs(normal.Y) + reachZ * Math.Abs(normal.Z);
            double nearest = middle - reach;
            double farthest = middle + reach;
            bool isAlongAxes = (normal.X == 0f ? 1 : 0) + (normal.Y == 0f ? 1 : 0) + (normal.Z == 0f ? 1 : 0) == 2;
            isBehind = !(nearest >= 0);
            isBefore = isAlongAxes ? !(farthest <= 0) || nearest >= 0 : !(farthest < 0);
        }
    }
}
