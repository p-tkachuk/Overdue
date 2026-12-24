using System;

namespace Overdue.Maps
{
    /// <summary>The leaves of each cluster of a map.</summary>
    internal sealed class ClusterLeaves
    {
        // The numbers of the leaves, sorted by their clusters, and where those of each cluster end.
        private readonly int[] leaves;
        private readonly int[] ends;

        /// <param name="count">How many clusters there are; 0 when the map does not say what can be seen.</param>
        public ClusterLeaves(MapFile map, int count)
        {
            ends = new int[count];
            foreach (FileLeaf leaf in map.Leaves)
            {
                if (IsInCluster(leaf))
                {
                    ends[leaf.Cluster]++;
                }
            }

            for (int cluster = 1; cluster < count; cluster++)
            {
                ends[cluster] += ends[cluster - 1];
            }

            leaves = new int[count == 0 ? 0 : ends[count - 1]];
            var next = (int[])ends.Clone();
            for (int number = map.Leaves.Length - 1; number >= 0; number--)
            {
                FileLeaf leaf = map.Leaves[number];
                if (IsInCluster(leaf))
                {
                    leaves[--next[leaf.Cluster]] = number;
                }
            }
        }

        /// <summary>The numbers of a cluster's leaves.</summary>
        public ReadOnlySpan<int> Of(int cluster)
        {
            int first = cluster == 0 ? 0 : ends[cluster - 1];
            return new ReadOnlySpan<int>(leaves, first, ends[cluster] - first);
        }

        private bool IsInCluster(in FileLeaf leaf) => leaf.Cluster >= 0 && ends.Length > 0;
    }
}
