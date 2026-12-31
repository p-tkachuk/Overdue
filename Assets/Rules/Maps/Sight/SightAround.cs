using System;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// The clusters of a map that can be seen from near a place: from each cluster that is within a few units of it
    /// along every axis. By this the game has it who and what in a map is in sight. In a map that does not say what
    /// can be seen from where, all are seen from every cluster.
    /// </summary>
    internal sealed class SightAround
    {
        // Of the leaves that are so near, no more than these count.
        private const int MOST_LEAVES = 64;

        private static readonly Vector3 AROUND = new Vector3(8);

        private readonly MapSpace space;
        private readonly LeavesInBox touched;
        private readonly bool isAsInFile;

        // What can be seen, and what could be from the clusters that were near before.
        private ClusterSet seen;
        private ClusterSet seenBefore;

        // The clusters near the place, and those near the one before it.
        private int[] near = new int[MOST_LEAVES];
        private int[] nearBefore = new int[MOST_LEAVES];
        private int count;
        private Vector3 place;
        private bool hasLooked;

        /// <param name="isAsInFile">Whether it goes by the rows of the file also where they are mended.</param>
        public SightAround(MapSpace space, bool isAsInFile)
        {
            this.space = space;
            this.isAsInFile = isAsInFile;
            touched = new LeavesInBox(space.Tree);
            seen = new ClusterSet(space.Rows.Count);
            seenBefore = new ClusterSet(space.Rows.Count);
        }

        /// <summary>Whether a cluster can be seen from near the place. No cluster, -1, never can.</summary>
        public bool Has(int cluster) => space.IsDivided ? seen.Has(cluster) : cluster >= 0 && count > 0;

        /// <returns>Whether other clusters can be seen than from the last place.</returns>
        public bool GoTo(Vector3 place)
        {
            if (hasLooked && place == this.place)
            {
                return false;
            }

            this.place = place;
            bool isFirst = !hasLooked;
            hasLooked = true;
            int countBefore = count;
            (near, nearBefore) = (nearBefore, near);
            FindNear();
            if (!space.IsDivided)
            {
                return isFirst || (count > 0) != (countBefore > 0);
            }

            if (!isFirst && count == countBefore && near.AsSpan(0, count).SequenceEqual(nearBefore.AsSpan(0, count)))
            {
                return false;
            }

            (seen, seenBefore) = (seenBefore, seen);
            seen.Clear();
            for (int index = 0; index < count; index++)
            {
                if (isAsInFile)
                {
                    space.Rows.AddAsInFile(near[index], seen);
                }
                else
                {
                    space.Rows.AddSeenFrom(near[index], seen);
                }
            }

            // From other clusters one can see the same.
            return isFirst || !seen.Bits.AsSpan().SequenceEqual(seenBefore.Bits);
        }

        // A leaf within a wall has no cluster, and adds nothing.
        private void FindNear()
        {
            count = 0;
            int leaves = 0;
            touched.Begin(place - AROUND, place + AROUND);
            while (leaves < MOST_LEAVES && touched.TryNext(out int leaf))
            {
                leaves++;
                int cluster = space.File.Leaves[leaf].Cluster;
                if (cluster >= 0 && Array.IndexOf(near, cluster, 0, count) < 0)
                {
                    near[count++] = cluster;
                }
            }
        }
    }
}
