using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>The directions that models have for normals, by their numbers.</summary>
    internal sealed class NormalTable
    {
        private const int BITS = 11;
        private const int COUNT = 1 << BITS;

        /// <summary>What of a normal's number counts.</summary>
        public const int MASK = COUNT - 1;


        /// <param name="table">In any order; empty when the copy does not have it.</param>
        public NormalTable(byte[] table)
        {
            Upwards = new Vector3[COUNT];
            Array.Fill(Upwards, Vector3.UnitZ);
            if (table != null && table.Length == COUNT * Floats.VECTOR)
            {
                Normals = Numbered(table);
            }
        }

        /// <summary>The normal of each number; null when the copy does not have them.</summary>
        public Vector3[] Normals { get; }

        /// <summary>The same for a frame that was never filled in: straight up for each number.</summary>
        public Vector3[] Upwards { get; }

        // They are numbered by their X, and no two have the same.
        private static Vector3[] Numbered(byte[] table)
        {
            var normals = new Vector3[COUNT];
            for (int index = 0; index < COUNT; index++)
            {
                normals[index] = Floats.Vector(table, index * Floats.VECTOR);
            }

            Array.Sort(normals, (one, other) => one.X.CompareTo(other.X));
            return normals;
        }
    }
}
