using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>The leaves of a map that are in sight from a place.</summary>
    internal sealed class LeavesInSight
    {
        // How far below the eye, or above it under water, there is another place from which one sees too.
        private const float TO_OTHER_PLACE = 16f;

        private const int EMPTY = 0;
        private const int SOLID = 1;
        private const int NO_CLUSTER = -1;

        private readonly MapSpace space;
        private readonly ClusterSet seen;
        private bool hasLooked;

        // What was seen from the last time that the place was in a cluster.
        private int cluster = NO_CLUSTER;
        private int otherCluster = NO_CLUSTER;

        public LeavesInSight(MapSpace space)
        {
            this.space = space;
            seen = new ClusterSet(space.Rows.Count);
            Areas = new JoinedAreas(space.File);
        }

        /// <summary>The areas that are joined to that of the place, unless <see cref="AreAll"/>.</summary>
        public JoinedAreas Areas { get; }

        /// <summary>Whether everything can be seen, as from within a wall.</summary>
        public bool AreAll { get; private set; } = true;

        /// <summary>
        /// Whether a cluster can be seen, unless <see cref="AreAll"/>. Its leaves need not all be in sight.
        /// </summary>
        public bool HasCluster(int cluster) => seen.Has(cluster);

        public bool Has(int leaf)
        {
            if (AreAll)
            {
                return true;
            }

            ref readonly FileLeaf file = ref space.File.Leaves[leaf];
            return seen.Has(file.Cluster) && Areas.Has(file.Area);
        }

        /// <param name="open">The numbers of the passages that are open; null when all are.</param>
        /// <returns>Whether other leaves may be in sight than the last time.</returns>
        public bool LookFrom(Vector3 eye, ISet<int> open)
        {
            bool wereAll = AreAll;
            bool isFirst = !hasLooked;
            hasLooked = true;
            FileLeaf leaf = space.IsDivided ? LeafAt(eye) : default;
            AreAll = !space.IsDivided || leaf.Cluster == NO_CLUSTER;
            if (AreAll)
            {
                return isFirst || !wereAll;
            }

            // Both have to be told of the new place, also when the first one has changed.
            bool areOthersSeen = GoTo(leaf.Cluster, OtherClusterAt(eye, leaf));
            bool areOthersJoined = Areas.GoTo(leaf.Area, open);
            return isFirst || wereAll || areOthersSeen || areOthersJoined;
        }

        private FileLeaf LeafAt(Vector3 place) => space.File.Leaves[space.Tree.LeafAt(place)];

        // The cluster on the other side of a surface of water that is close, or else mostly the same one.
        private int OtherClusterAt(Vector3 eye, FileLeaf leaf)
        {
            eye.Z += leaf.Contents == EMPTY ? -TO_OTHER_PLACE : TO_OTHER_PLACE;
            FileLeaf other = LeafAt(eye);
            return (other.Contents & SOLID) != 0 || other.Cluster == NO_CLUSTER ? leaf.Cluster : other.Cluster;
        }

        // Tells whether one of the two is another one than before.
        private bool GoTo(int newCluster, int newOther)
        {
            if (newCluster == cluster && newOther == otherCluster)
            {
                return false;
            }

            cluster = newCluster;
            otherCluster = newOther;
            seen.Clear();
            space.Rows.AddSeenFrom(cluster, seen);
            if (otherCluster != cluster)
            {
                space.Rows.AddSeenFrom(otherCluster, seen);
            }

            return true;
        }
    }
}
