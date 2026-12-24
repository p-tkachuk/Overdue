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

        public static TriangleTable Read(byte[] file, ModelHeader header)
        {
            var corners = new ushort[header.TriangleCount * CORNERS];
            for (int index = 0; index < corners.Length; index++)
            {
                int at = header.Triangles + index / CORNERS * ModelHeader.TRIANGLE + index % CORNERS * sizeof(ushort);
                corners[index] = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(at));
                if (corners[index] >= header.PlaceCount)
                {
                    throw new InvalidDataException(
                        $"A triangle has the place {corners[index]} of {header.PlaceCount}.");
                }
            }

            return new TriangleTable(corners);
        }
    }
}
