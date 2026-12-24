using System;

namespace Overdue.Maps
{
    /// <summary>Some of the clusters of a map.</summary>
    internal sealed class ClusterSet
    {
        /// <summary>How many clusters have their bit in one byte. The first one has the lowest.</summary>
        public const int IN_A_BYTE = 8;

        /// <param name="count">How many clusters the map has.</param>
        public ClusterSet(int count)
        {
            Bits = new byte[BytesFor(count)];
        }

        /// <summary>A bit for each cluster, as in the file.</summary>
        public byte[] Bits { get; }

        /// <summary>How many bytes the bits of so many clusters take up.</summary>
        public static int BytesFor(int count) => (count + IN_A_BYTE - 1) / IN_A_BYTE;

        /// <summary>Whether a cluster is among them. No cluster, -1, never is.</summary>
        public bool Has(int cluster) =>
            cluster >= 0 && (Bits[cluster / IN_A_BYTE] & (1 << (cluster % IN_A_BYTE))) != 0;

        public void Add(int cluster) => Bits[cluster / IN_A_BYTE] |= (byte)(1 << (cluster % IN_A_BYTE));

        public void Clear() => Array.Clear(Bits, 0, Bits.Length);
    }
}
