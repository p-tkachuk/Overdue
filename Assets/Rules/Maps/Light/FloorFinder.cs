using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>Finds the first face of the world below a place whose lightmap covers the point under it.</summary>
    internal sealed class FloorFinder
    {
        // For a tree that is deeper, which none of the game is, the memory is not taken from the stack.
        private const int DEEPEST_ON_STACK = 256;

        private readonly MapFile map;

        // For each face of the file, null for one that is passed by.
        private readonly FaceLight[] floors;

        // How many nodes can lie on the way from the first one to a leaf.
        private readonly int depth;

        /// <param name="lights">The samples of each face of the file.</param>
        /// <exception cref="InvalidDataException">The map's tree is none.</exception>
        public FloorFinder(MapFile map, IReadOnlyList<FaceLight> lights)
        {
            this.map = map;
            depth = MeasureDepth(map.Nodes);
            floors = new FaceLight[map.Faces.Length];
            FileBody world = map.Bodies[0];
            for (int number = world.FirstFace; number < world.FirstFace + world.FaceCount; number++)
            {
                FileFace face = map.Faces[number];
                float normal = map.Planes[face.Plane].Normal.Z;
                bool looksUp = face.LooksBack ? normal < 0 : normal > 0;
                bool isWater = FinishFlags.Has(map.Finishes[face.Finish].Flags, FinishFlags.WATER);
                if (looksUp && !isWater)
                {
                    floors[number] = lights[number];
                }
            }
        }

        /// <param name="farthest">How far below the place it may be.</param>
        /// <param name="sample">The number of the sample at the point under the place, or of the one before it.</param>
        /// <returns>Whether there is one.</returns>
        public bool TryFind(Vector3 place, double farthest, out FaceLight floor, out int sample)
        {
            // The nodes whose plane the line crosses, but which lie below the part of it that is looked at.
            Span<Crossing> ahead = depth <= DEEPEST_ON_STACK ? stackalloc Crossing[depth] : new Crossing[depth];
            int count = 0;
            int node = map.Nodes.Length > 0 ? 0 : -1;
            double top = place.Z;
            double bottom = place.Z - farthest;
            while (true)
            {
                while (node >= 0)
                {
                    FilePlane plane = map.Planes[map.Nodes[node].Plane];
                    double beside =
                        (double)plane.Normal.X * place.X + (double)plane.Normal.Y * place.Y - plane.Distance;
                    bool beginsInFront = beside + plane.Normal.Z * top >= 0;
                    bool endsInFront = beside + plane.Normal.Z * bottom >= 0;
                    if (beginsInFront != endsInFront)
                    {
                        double height = Math.Clamp(-beside / plane.Normal.Z, bottom, top);
                        ahead[count++] = new Crossing(node, height, bottom);
                        bottom = height;
                    }

                    node = beginsInFront ? map.Nodes[node].Front : map.Nodes[node].Back;
                }

                if (count == 0)
                {
                    floor = null;
                    sample = 0;
                    return false;
                }

                Crossing crossing = ahead[--count];
                FileNode crossed = map.Nodes[crossing.Node];
                if (TryMeet(crossed, place.X, place.Y, crossing.Height, out floor, out sample))
                {
                    return true;
                }

                // A line that goes down comes to the back of a plane that looks up.
                node = map.Planes[crossed.Plane].Normal.Z > 0 ? crossed.Back : crossed.Front;
                top = crossing.Height;
                bottom = crossing.Bottom;
            }
        }

        private bool TryMeet(FileNode node, double x, double y, double z, out FaceLight floor, out int sample)
        {
            for (int number = node.FirstFace; number < node.FirstFace + node.FaceCount; number++)
            {
                floor = floors[number];
                if (floor == null)
                {
                    continue;
                }

                (double column, double row) = floor.Grid.Locate(x, y, z);
                if (floor.Grid.Covers(column, row))
                {
                    sample = floor.HasSamples ? (int)row * floor.Width + (int)column : 0;
                    return true;
                }
            }

            floor = null;
            sample = 0;
            return false;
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

        // A node whose plane the line crosses, and how far the line goes on behind it.
        private readonly struct Crossing
        {
            public Crossing(int node, double height, double bottom)
            {
                Node = node;
                Height = height;
                Bottom = bottom;
            }

            public int Node { get; }

            public double Height { get; }

            public double Bottom { get; }
        }
    }
}
