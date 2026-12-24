using System;
using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>The faces of a map through which one looks at the sky, and the leaves they belong to.</summary>
    internal sealed class SkyWindows
    {
        private readonly MapFile map;

        // For each face of the file; null for one that is no window.
        private readonly SkyWindow[] windows;

        public SkyWindows(MapFile map)
        {
            this.map = map;
            windows = new SkyWindow[map.Faces.Length];
            FileBody world = map.Bodies[0];
            for (int number = world.FirstFace; number < world.FirstFace + world.FaceCount; number++)
            {
                FileFace face = map.Faces[number];
                if (FinishFlags.Has(map.Finishes[face.Finish].Flags, FinishFlags.SKY))
                {
                    windows[number] = new SkyWindow(Count++, face, map.Planes[face.Plane]);
                    MostCorners = Math.Max(MostCorners, face.Outline.Count);
                }
            }

            Leaves = FindLeaves();
        }

        /// <summary>How many windows there are.</summary>
        public int Count { get; }

        /// <summary>How many corners a window has at most.</summary>
        public int MostCorners { get; }

        /// <summary>The numbers of the leaves that have windows.</summary>
        public IReadOnlyList<int> Leaves { get; }

        /// <summary>The window at an index in <see cref="MapFile.LeafFaces"/>; null when that face is none.</summary>
        public SkyWindow OfLeafFace(int index) => windows[map.LeafFaces[index]];

        private int[] FindLeaves()
        {
            // How many of the faces of the leaves are windows, up to each. So no leaf is looked through face by face,
            // which would take for ever in a damaged map whose leaves all have all faces.
            var before = new int[map.LeafFaces.Length + 1];
            for (int index = 0; index < map.LeafFaces.Length; index++)
            {
                before[index + 1] = before[index] + (OfLeafFace(index) == null ? 0 : 1);
            }

            var found = new List<int>();
            for (int number = 0; number < map.Leaves.Length; number++)
            {
                FileLeaf leaf = map.Leaves[number];
                if (before[leaf.FirstFace + leaf.FaceCount] > before[leaf.FirstFace])
                {
                    found.Add(number);
                }
            }

            return found.ToArray();
        }
    }
}
