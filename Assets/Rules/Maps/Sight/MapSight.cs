using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>What can be seen of a map from the place that was last looked from.</summary>
    internal sealed class MapSight : ISight
    {
        private const int WORLD = 0;

        private readonly MapSpace space;
        private readonly LeavesInSight leaves;
        private readonly BoxesInSight boxes;
        private readonly SkyInSight sky;

        // By the numbers of the faces; only for when not all leaves are in sight.
        private readonly bool[] isFaceSeen;

        private Vector3 eye;

        public MapSight(MapSpace space)
        {
            this.space = space;
            leaves = new LeavesInSight(space);
            boxes = new BoxesInSight(space, leaves);
            sky = new SkyInSight(space, leaves);
            isFaceSeen = new bool[space.File.Faces.Length];
        }

        public bool LookFrom(Vector3 eye, ISet<int> open)
        {
            this.eye = eye;
            boxes.GoTo(eye);
            bool isChanged = leaves.LookFrom(eye, open);
            if (isChanged && !leaves.AreAll)
            {
                FindFaces();
            }

            return isChanged;
        }

        public bool CanSee(Face face) => face.Body != WORLD || leaves.AreAll || isFaceSeen[face.Number];

        public bool CanSee(Vector3 lowest, Vector3 highest) => boxes.Has(lowest, highest);

        public IReadOnlyList<SkyPiece> SkyWithin(IReadOnlyList<Plane> sides, Sky sky) =>
            this.sky.Within(eye, sides, sky);

        private void FindFaces()
        {
            Array.Clear(isFaceSeen, 0, isFaceSeen.Length);
            for (int cluster = 0; cluster < space.Rows.Count; cluster++)
            {
                if (!leaves.HasCluster(cluster))
                {
                    continue;
                }

                foreach (int number in space.Leaves.Of(cluster))
                {
                    ref readonly FileLeaf leaf = ref space.File.Leaves[number];
                    if (leaves.Areas.Has(leaf.Area))
                    {
                        AddFacesOf(leaf);
                    }
                }
            }
        }

        private void AddFacesOf(in FileLeaf leaf)
        {
            ushort[] faces = space.File.LeafFaces;
            for (int index = leaf.FirstFace; index < leaf.FirstFace + leaf.FaceCount; index++)
            {
                isFaceSeen[faces[index]] = true;
            }
        }
    }
}
