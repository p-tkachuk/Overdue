using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Tools.Inspection
{
    /// <summary>The simple shapes that stand for what the game does not draw. In any one space.</summary>
    public static class InspectionShapes
    {
        // Corner i of a box takes the high end of an axis where i has that axis's bit: 1 for X, 2 for Y, 4 for Z.
        private static readonly int[][] BOX_FACES =
        {
            new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 },
            new[] { 2, 6, 7, 3 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 },
        };

        // Ends of edges closer than this count as one, as two faces of a solid give a shared edge twice.
        private const float SAME_CORNER = 0.1f;

        /// <summary>The corners of a box that keeps to the axes, in the order the other methods expect.</summary>
        public static Vector3[] BoxCorners(Vector3 mins, Vector3 maxs)
        {
            var corners = new Vector3[8];
            for (int corner = 0; corner < corners.Length; corner++)
            {
                corners[corner] = new Vector3(
                    (corner & 1) == 0 ? mins.X : maxs.X,
                    (corner & 2) == 0 ? mins.Y : maxs.Y,
                    (corner & 4) == 0 ? mins.Z : maxs.Z);
            }

            return corners;
        }

        /// <param name="corners">The eight of a box, turned or not, in the order of <see cref="BoxCorners"/>.</param>
        public static IReadOnlyList<Vector3[]> BoxFaces(IReadOnlyList<Vector3> corners)
        {
            var faces = new Vector3[BOX_FACES.Length][];
            for (int face = 0; face < faces.Length; face++)
            {
                faces[face] = Array.ConvertAll(BOX_FACES[face], corner => corners[corner]);
            }

            return faces;
        }

        /// <summary>The twelve edges of a box, turned or not.</summary>
        /// <param name="corners">In the order of <see cref="BoxCorners"/>.</param>
        public static IReadOnlyList<(Vector3 Start, Vector3 End)> BoxEdges(IReadOnlyList<Vector3> corners)
        {
            var edges = new List<(Vector3, Vector3)>(12);
            for (int bit = 1; bit < 8; bit <<= 1)
            {
                for (int corner = 0; corner < 8; corner++)
                {
                    if ((corner & bit) == 0)
                    {
                        edges.Add((corners[corner], corners[corner | bit]));
                    }
                }
            }

            return edges;
        }

        /// <summary>
        /// The edges of the polygons, each once however many of them share it; edges of no length are left out.
        /// Linear in the corners.
        /// </summary>
        public static IReadOnlyList<(Vector3 Start, Vector3 End)> PolygonEdges(IEnumerable<Vector3[]> polygons)
        {
            var edges = new List<(Vector3, Vector3)>();
            var seen = new HashSet<((long, long, long), (long, long, long))>();
            foreach (Vector3[] polygon in polygons)
            {
                for (int corner = 0; corner < polygon.Length; corner++)
                {
                    Vector3 start = polygon[corner];
                    Vector3 end = polygon[(corner + 1) % polygon.Length];
                    (long, long, long) first = Snap(start);
                    (long, long, long) second = Snap(end);
                    if (first.Equals(second))
                    {
                        continue;
                    }

                    // Either way round it is the same edge.
                    var key = first.CompareTo(second) < 0 ? (first, second) : (second, first);
                    if (seen.Add(key))
                    {
                        edges.Add((start, end));
                    }
                }
            }

            return edges;
        }

        /// <summary>The marker of a thing that is only a point: its eight triangles.</summary>
        /// <param name="radius">From the centre to each of the six corners.</param>
        public static IReadOnlyList<Vector3[]> Octahedron(Vector3 centre, float radius)
        {
            var faces = new List<Vector3[]>(8);
            for (int octant = 0; octant < 8; octant++)
            {
                Vector3 x = centre + Vector3.UnitX * ((octant & 1) == 0 ? radius : -radius);
                Vector3 y = centre + Vector3.UnitY * ((octant & 2) == 0 ? radius : -radius);
                Vector3 z = centre + Vector3.UnitZ * ((octant & 4) == 0 ? radius : -radius);
                faces.Add(new[] { x, y, z });
            }

            return faces;
        }

        /// <summary>Three corners a triangle, a fan around each polygon's first corner: they are convex.</summary>
        public static Vector3[] Triangulate(IEnumerable<Vector3[]> polygons)
        {
            var corners = new List<Vector3>();
            foreach (Vector3[] polygon in polygons)
            {
                for (int corner = 1; corner < polygon.Length - 1; corner++)
                {
                    corners.Add(polygon[0]);
                    corners.Add(polygon[corner]);
                    corners.Add(polygon[corner + 1]);
                }
            }

            return corners.ToArray();
        }

        /// <summary>The smallest box that keeps to the axes around the points; both corners 0 without any.</summary>
        public static (Vector3 Mins, Vector3 Maxs) Measure(IEnumerable<Vector3> points)
        {
            var mins = new Vector3(float.MaxValue);
            var maxs = new Vector3(float.MinValue);
            bool isEmpty = true;
            foreach (Vector3 point in points)
            {
                mins = Vector3.Min(mins, point);
                maxs = Vector3.Max(maxs, point);
                isEmpty = false;
            }

            return isEmpty ? (Vector3.Zero, Vector3.Zero) : (mins, maxs);
        }

        private static (long, long, long) Snap(Vector3 point) =>
            ((long)Math.Round(point.X / SAME_CORNER), (long)Math.Round(point.Y / SAME_CORNER),
                (long)Math.Round(point.Z / SAME_CORNER));
    }
}
