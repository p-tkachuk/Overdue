using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// Whether what stands in a map can be seen from a place. For this the sight is a bit wider than for the map
    /// itself.
    /// </summary>
    internal sealed class BoxesInSight
    {
        private readonly MapSpace space;
        private readonly LeavesInSight leaves;
        private readonly LeavesInBox touched;
        private readonly SightAround seen;

        public BoxesInSight(MapSpace space, LeavesInSight leaves)
        {
            this.space = space;
            this.leaves = leaves;
            touched = new LeavesInBox(space.Tree);
            seen = new SightAround(space, isAsInFile: false);
        }

        /// <summary>Goes to where the leaves in sight are looked at from.</summary>
        public void GoTo(Vector3 place) => seen.GoTo(place);

        public bool Has(Vector3 lowest, Vector3 highest)
        {
            if (leaves.AreAll)
            {
                return true;
            }

            bool isSeen = false;
            bool isJoined = false;
            touched.Begin(lowest, highest);
            while (touched.TryNext(out int number))
            {
                ref readonly FileLeaf leaf = ref space.File.Leaves[number];
                isSeen = isSeen || seen.Has(leaf.Cluster);
                isJoined = isJoined || leaves.Areas.Has(leaf.Area);
                if (isSeen && isJoined)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
