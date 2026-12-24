using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Collision
{
    /// <summary>
    /// Finds those of many things that lie near the way of a box. All things together have bounds, and so has each half
    /// of them, each half of a half, and so on down to the single thing. Where the way does not come near some bounds,
    /// nothing in them is looked at.
    /// </summary>
    internal sealed class BoundsTree
    {
        // The bounds of what a node has below it. The first half of that begins at the next node.
        private readonly struct Node
        {
            public readonly Bounds Bounds;

            // The first node after all that is below this one.
            public readonly int Next;

            // Which thing it is; NOT_ONE for a node with more.
            public readonly int Thing;

            public Node(in Bounds bounds, int next, int thing)
            {
                Bounds = bounds;
                Next = next;
                Thing = thing;
            }
        }

        private const int NOT_ONE = -1;

        private readonly Node[] nodes;

        /// <param name="bounds">Of each of the things.</param>
        public BoundsTree(IReadOnlyList<Bounds> bounds)
        {
            var things = new int[bounds.Count];
            for (int thing = 0; thing < things.Length; thing++)
            {
                things[thing] = thing;
            }

            nodes = new Node[Math.Max(0, 2 * things.Length - 1)];
            if (things.Length > 0)
            {
                Fill(0, bounds, things, new float[things.Length], 0, things.Length);
            }
        }

        /// <summary>Around all things; nothing when there are none.</summary>
        public Bounds Bounds => nodes.Length > 0 ? nodes[0].Bounds : default;

        /// <summary>
        /// Goes on to the next thing that the way comes near to before a time. Each is found once, in no order.
        /// </summary>
        /// <param name="node">Where to go on: 0 at first, and then as it was left.</param>
        public bool FindNext(ref int node, in Path path, double until, out int thing)
        {
            while (node < nodes.Length)
            {
                ref readonly Node here = ref nodes[node];
                if (!path.ComesNear(here.Bounds, until))
                {
                    node = here.Next;
                    continue;
                }

                node++;
                if (here.Thing != NOT_ONE)
                {
                    thing = here.Thing;
                    return true;
                }
            }

            thing = NOT_ONE;
            return false;
        }

        // Fills the nodes from this one on with some of the things, and gives the bounds of them all.
        private Bounds Fill(int node, IReadOnlyList<Bounds> bounds, int[] things, float[] keys, int start, int count)
        {
            if (count == 1)
            {
                Bounds single = bounds[things[start]];
                nodes[node] = new Node(single, node + 1, things[start]);
                return single;
            }

            SortAlongTheLongest(bounds, things, keys, start, count);
            int half = count / 2;
            int second = node + 2 * half;
            Bounds all = Fill(node + 1, bounds, things, keys, start, half)
                .With(Fill(second, bounds, things, keys, start + half, count - half));
            nodes[node] = new Node(all, node + 2 * count - 1, NOT_ONE);
            return all;
        }

        // Sorts some of the things by their middles, along the axis on which these lie farthest apart.
        private static void SortAlongTheLongest(
            IReadOnlyList<Bounds> bounds, int[] things, float[] keys, int start, int count)
        {
            Vector3 lowest = bounds[things[start]].Middle;
            Vector3 highest = lowest;
            for (int index = start + 1; index < start + count; index++)
            {
                Vector3 middle = bounds[things[index]].Middle;
                lowest = Vector3.Min(lowest, middle);
                highest = Vector3.Max(highest, middle);
            }

            Vector3 size = highest - lowest;
            for (int index = start; index < start + count; index++)
            {
                Vector3 middle = bounds[things[index]].Middle;
                keys[index] = size.X >= size.Y && size.X >= size.Z ? middle.X
                    : size.Y >= size.Z ? middle.Y : middle.Z;
            }

            Array.Sort(keys, things, start, count);
        }
    }
}
