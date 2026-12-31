using System;
using System.IO;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>
    /// Which clusters can be seen from each cluster, as the map's file has it, and if so asked, mended where the file sees
    /// one way only. It never changes.
    /// </summary>
    internal sealed class ClusterRows
    {
        private const int NUMBER_SIZE = 4;

        // Two offsets, of which the second is of no use here.
        private const int ENTRY_SIZE = 2 * NUMBER_SIZE;

        // A leaf names its cluster by a number of two bytes.
        private const int MOST_CLUSTERS = short.MaxValue + 1;

        private readonly byte[] table;
        private readonly int rowLength;

        // Null when they stay as the file has them.
        private readonly OneSidedSight oneSided;

        /// <param name="isMended">Whether each cluster also sees those that see it.</param>
        /// <exception cref="InvalidDataException">The rows are damaged, or a leaf's cluster has none.</exception>
        public ClusterRows(MapFile map, bool isMended)
        {
            table = map.Sight;
            Count = table.Length == 0 ? 0 : ReadCount();
            rowLength = ClusterSet.BytesFor(Count);
            for (int cluster = 0; cluster < Count; cluster++)
            {
                CheckRow(cluster);
            }

            foreach (FileLeaf leaf in map.Leaves)
            {
                FormatGuard.Require(
                    Count == 0 || leaf.Cluster < Count, "A leaf of the map has a cluster that sees nothing.");
            }

            // It asks these rows themselves, which are still as the file has them.
            oneSided = isMended ? new OneSidedSight(this) : null;
        }

        /// <summary>How many clusters there are; 0 when the map does not say what can be seen.</summary>
        public int Count { get; }

        /// <summary>Adds the clusters that can be seen from a cluster.</summary>
        public void AddSeenFrom(int cluster, ClusterSet seen)
        {
            AddAsInFile(cluster, seen);
            oneSided?.AddTo(cluster, seen);
        }

        /// <summary>The same as the file has it, also where the rows are mended. What is heard goes by this.</summary>
        public void AddAsInFile(int cluster, ClusterSet seen)
        {
            byte[] bits = seen.Bits;
            int at = OffsetOf(cluster);
            int filled = 0;
            while (filled < rowLength)
            {
                byte next = table[at++];
                if (next != 0)
                {
                    bits[filled++] |= next;
                }
                else
                {
                    filled += table[at++];
                }
            }
        }

        private int ReadCount()
        {
            FormatGuard.Require(table.Length >= NUMBER_SIZE, "The map's table of sight is broken off.");
            int count = BitConverter.ToInt32(table, 0);
            FormatGuard.Require(count >= 0 && count <= MOST_CLUSTERS, "The map has more clusters than it can have.");
            FormatGuard.RequireRange(
                table.Length, NUMBER_SIZE, (long)count * ENTRY_SIZE, "The map's list of rows of sight");
            return count;
        }

        // Goes through a row as it is done when somebody looks, so that nothing can go wrong then.
        private void CheckRow(int cluster)
        {
            int at = OffsetOf(cluster);
            FormatGuard.Require(at >= 0 && at < table.Length, "A row of sight lies outside of the map's table.");
            int filled = 0;
            while (filled < rowLength)
            {
                FormatGuard.Require(at < table.Length, "A row of sight of the map is broken off.");
                if (table[at++] != 0)
                {
                    filled++;
                    continue;
                }

                FormatGuard.Require(at < table.Length, "A row of sight of the map is broken off.");
                FormatGuard.Require(table[at] != 0, "A row of sight of the map has a 0 that stands for nothing.");
                filled += table[at++];
            }
        }

        private int OffsetOf(int cluster) => BitConverter.ToInt32(table, NUMBER_SIZE + cluster * ENTRY_SIZE);
    }
}
