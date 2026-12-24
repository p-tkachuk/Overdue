using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// Whether what stands in a map can be seen from a place. For this the sight is a bit wider than for the map
    /// itself.
    /// </summary>
    internal sealed class BoxesInSight
    {
        // From all clusters so near to the eye one sees too, along each axis.
        private static readonly Vector3 AROUND = new Vector3(8);

        private readonly MapSpace space;
        private readonly LeavesInSight leaves;
        private readonly LeavesInBox touched;

        private readonly ClusterSet near;
        private readonly ClusterSet seen;
        private Vector3 eye;
        private bool isSeenKnown;

        public BoxesInSight(MapSpace space, LeavesInSight leaves)
        {
            this.space = space;
            this.leaves = leaves;
            touched = new LeavesInBox(space.Tree);
            near = new ClusterSet(space.Rows.Count);
            seen = new ClusterSet(space.Rows.Count);
        }

        /// <summary>Goes to where the leaves in sight are looked at from.</summary>
        public void GoTo(Vector3 place)
        {
            isSeenKnown &= place == eye;
            eye = place;
        }

        public bool Has(Vector3 lowest, Vector3 highest)
        {
            if (leaves.AreAll)
            {
                return true;
            }

            if (!isSeenKnown)
            {
                LookAround();
                isSeenKnown = true;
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

        private void LookAround()
        {
            near.Clear();
            seen.Clear();
            touched.Begin(eye - AROUND, eye + AROUND);
            while (touched.TryNext(out int number))
            {
                int cluster = space.File.Leaves[number].Cluster;
                if (cluster >= 0 && !near.Has(cluster))
                {
                    near.Add(cluster);
                    space.Rows.AddSeenFrom(cluster, seen);
                }
            }
        }
    }
}
