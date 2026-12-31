using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// The areas of a map that are joined to that of the place that was last gone to, and what is in sight from near
    /// that place.
    /// </summary>
    internal sealed class MapAreas : IAreas
    {
        // What touches more clusters or leaves than these is too wide to go by them.
        private const int MOST_CLUSTERS = 16;
        private const int MOST_LEAVES = 128;

        private readonly MapSpace space;
        private readonly JoinedAreas joined;
        private readonly SightAround seen;
        private readonly LeavesInBox touched;
        private readonly int[] clusters = new int[MOST_CLUSTERS];

        public MapAreas(MapSpace space)
        {
            this.space = space;
            joined = new JoinedAreas(space.File);
            seen = new SightAround(space, isAsInFile: true);
            touched = new LeavesInBox(space.Tree);
        }

        public bool GoTo(Vector3 place, ISet<int> open)
        {
            // Both have to be told of the new place, also when the first one has changed.
            bool areOthersJoined = joined.GoTo(space.File.Leaves[space.Tree.LeafAt(place)].Area, open);
            bool areOthersSeen = seen.GoTo(place);
            return areOthersJoined || areOthersSeen;
        }

        public bool IsInSight(Vector3 lowest, Vector3 highest)
        {
            int leaves = 0;
            int count = 0;
            touched.Begin(lowest, highest);
            while (touched.TryNext(out int leaf))
            {
                leaves++;
                int cluster = space.File.Leaves[leaf].Cluster;
                if (seen.Has(cluster))
                {
                    return true;
                }

                if (cluster >= 0 && count <= MOST_CLUSTERS && Array.IndexOf(clusters, cluster, 0, count) < 0)
                {
                    if (count < MOST_CLUSTERS)
                    {
                        clusters[count] = cluster;
                    }

                    count++;
                }
            }

            // Something so wide is in sight with any leaf below the node that first divides it, touched or not.
            return (leaves >= MOST_LEAVES || count > MOST_CLUSTERS) && IsSeenBelowSplit(lowest, highest);
        }

        public bool AreJoinedTo(Vector3 lowest, Vector3 highest)
        {
            touched.Begin(lowest, highest);
            while (touched.TryNext(out int leaf))
            {
                if (joined.Has(space.File.Leaves[leaf].Area))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsSeenBelowSplit(Vector3 lowest, Vector3 highest)
        {
            touched.BeginBelowSplit(lowest, highest);
            while (touched.TryNext(out int leaf))
            {
                if (seen.Has(space.File.Leaves[leaf].Cluster))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
