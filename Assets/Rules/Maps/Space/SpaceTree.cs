using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>The tree that divides the space of a map into leaves.</summary>
    internal sealed class SpaceTree
    {
        private readonly FileNode[] nodes;
        private readonly FilePlane[] planes;

        /// <exception cref="InvalidDataException">It is no tree.</exception>
        public SpaceTree(MapFile map)
        {
            nodes = map.Nodes;
            planes = map.Planes;
            Depth = MeasureDepth(nodes);
        }

        /// <summary>Whether there is none, so that no place is in any leaf.</summary>
        public bool IsEmpty => nodes.Length == 0;

        /// <summary>How many nodes can lie on the way from the first one to a leaf.</summary>
        public int Depth { get; }

        /// <summary>The number of the leaf that a place is in, in a tree that is not empty.</summary>
        public int LeafAt(Vector3 place)
        {
            int node = 0;
            while (node >= 0)
            {
                ref readonly FilePlane plane = ref planes[nodes[node].Plane];
                double before = (double)plane.Normal.X * place.X + (double)plane.Normal.Y * place.Y
                    + (double)plane.Normal.Z * place.Z - plane.Distance;
                node = before >= 0 ? nodes[node].Front : nodes[node].Back;
            }

            return -1 - node;
        }

        /// <summary>A node, and the plane that divides its space.</summary>
        public ref readonly FileNode Node(int number, out FilePlane plane)
        {
            plane = planes[nodes[number].Plane];
            return ref nodes[number];
        }

        private static int MeasureDepth(FileNode[] nodes)
        {
            int deepest = 0;
            var isReached = new bool[nodes.Length];
            var ahead = new Stack<(int Node, int Depth)>();
            ahead.Push((nodes.Length > 0 ? 0 : -1, 1));
            while (ahead.Count > 0)
            {
                (int node, int nodeDepth) = ahead.Pop();
                if (node >= 0)
                {
                    FormatGuard.Require(!isReached[node], "The map's tree leads round in a circle.");
                    isReached[node] = true;
                    deepest = Math.Max(deepest, nodeDepth);
                    ahead.Push((nodes[node].Front, nodeDepth + 1));
                    ahead.Push((nodes[node].Back, nodeDepth + 1));
                }
            }

            return deepest;
        }
    }
}
