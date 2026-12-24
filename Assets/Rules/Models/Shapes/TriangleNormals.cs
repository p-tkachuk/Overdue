using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>Works out normals from the triangles that have a place, the large ones counting more.</summary>
    internal sealed class TriangleNormals
    {
        private readonly TriangleTable triangles;

        public TriangleNormals(TriangleTable triangles)
        {
            this.triangles = triangles;
        }

        /// <param name="normals">Gets one for each place, 1 long; straight up where no triangle says anything.</param>
        public void WorkOut(ReadOnlySpan<Vector3> places, Span<Vector3> normals)
        {
            normals.Clear();
            ReadOnlySpan<ushort> corners = triangles.Corners;
            for (int corner = 0; corner + 2 < corners.Length; corner += TriangleTable.CORNERS)
            {
                int first = corners[corner];
                int second = corners[corner + 1];
                int third = corners[corner + 2];
                Vector3 across = Across(places[first], places[second], places[third]);
                Add(ref normals[first], across);
                Add(ref normals[second], across);
                Add(ref normals[third], across);
            }

            for (int place = 0; place < normals.Length; place++)
            {
                Vector3 sum = normals[place];
                float length = MathF.Sqrt(sum.X * sum.X + sum.Y * sum.Y + sum.Z * sum.Z);
                normals[place] = length > 0f && !float.IsInfinity(length)
                    ? new Vector3(sum.X / length, sum.Y / length, sum.Z / length)
                    : Vector3.UnitZ;
            }
        }

        // The cross product of the ways from the first corner to the third and to the second. Its length is twice the
        // size of the triangle. Written out, as it is quick only so where the runtime knows no vectors.
        private static Vector3 Across(in Vector3 first, in Vector3 second, in Vector3 third)
        {
            float oneX = third.X - first.X, oneY = third.Y - first.Y, oneZ = third.Z - first.Z;
            float otherX = second.X - first.X, otherY = second.Y - first.Y, otherZ = second.Z - first.Z;
            return new Vector3(
                oneY * otherZ - oneZ * otherY, oneZ * otherX - oneX * otherZ, oneX * otherY - oneY * otherX);
        }

        private static void Add(ref Vector3 sum, in Vector3 more)
        {
            sum.X += more.X;
            sum.Y += more.Y;
            sum.Z += more.Z;
        }
    }
}
