using System;
using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>
    /// The clusters that see a cluster and are not told of as seen from it. Who can be seen from a place can see that
    /// place too, so there the map's rows have left something out, and the level has a hole. It never changes.
    /// </summary>
    internal sealed class OneSidedSight
    {
        // By the number of the cluster that does not see them.
        private readonly int[][] unseen;

        /// <param name="rows">As the map's file has them.</param>
        public OneSidedSight(ClusterRows rows)
        {
            var seen = new ClusterSet(rows.Count);
            var seers = new List<int>[rows.Count];
            for (int cluster = 0; cluster < seers.Length; cluster++)
            {
                seers[cluster] = new List<int>();
            }

            for (int seer = 0; seer < seers.Length; seer++)
            {
                LookFrom(seer, rows, seen);
                NoteSeer(seer, seen, seers);
            }

            unseen = new int[seers.Length][];
            for (int cluster = 0; cluster < seers.Length; cluster++)
            {
                LookFrom(cluster, rows, seen);
                seers[cluster].RemoveAll(seen.Has);
                unseen[cluster] = seers[cluster].Count == 0 ? Array.Empty<int>() : seers[cluster].ToArray();
            }
        }

        /// <summary>Adds the clusters that see this one, and that its own row leaves out.</summary>
        public void AddTo(int cluster, ClusterSet seen)
        {
            foreach (int seer in unseen[cluster])
            {
                seen.Add(seer);
            }
        }

        private static void LookFrom(int cluster, ClusterRows rows, ClusterSet seen)
        {
            seen.Clear();
            rows.AddSeenFrom(cluster, seen);
        }

        // Adds the seer to those of each cluster that it sees.
        private static void NoteSeer(int seer, ClusterSet seen, List<int>[] seers)
        {
            for (int cluster = 0; cluster < seers.Length; cluster++)
            {
                if (seen.Has(cluster))
                {
                    seers[cluster].Add(seer);
                }
            }
        }
    }
}
