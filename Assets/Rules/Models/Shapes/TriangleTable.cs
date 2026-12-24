using System;
using System.Buffers.Binary;
using System.IO;

namespace Overdue.Models
{
    /// <summary>
    /// The triangles that a model's file lists beside those that are drawn: spots are on them, and normals come from
    /// them.
    /// </summary>
    internal sealed class TriangleTable
    {
        /// <summary>How many corners a triangle has.</summary>
        public const int CORNERS = 3;

        private readonly ushort[] corners;

        private TriangleTable(ushort[] corners)
        {
            this.corners = corners;
        }

        /// <summary>The numbers of the places, three for each triangle. Each is one that the model has.</summary>
        public ReadOnlySpan<ushort> Corners => corners;

        public int Count => corners.Length / CORNERS;

        public long Size => (long)corners.Length * sizeof(ushort);

        /// <param name="start">Where the table begins.</param>
        /// <param name="size">The bytes of a triangle, which begins with the numbers of its places.</param>
        /// <param name="placeCount">How many places the model has.</param>
        public static TriangleTable Read(byte[] file, int start, int count, int size, int placeCount)
        {
            var corners = new ushort[count * CORNERS];
            for (int index = 0; index < corners.Length; index++)
            {
                int at = start + index / CORNERS * size + index % CORNERS * sizeof(ushort);
                corners[index] = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(at));
                if (corners[index] >= placeCount)
                {
                    throw new InvalidDataException($"A triangle has the place {corners[index]} of {placeCount}.");
                }
            }

            return new TriangleTable(corners);
        }
    }
}
