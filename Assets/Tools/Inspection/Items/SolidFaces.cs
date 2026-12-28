using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tools.Inspection
{
    /// <summary>Works out the faces of a solid, which the map gives by the planes of its sides.</summary>
    internal static class SolidFaces
    {
        // Wider than any map: a face that still reaches this far out has nothing to close it.
        private const double WIDEST = 131072.0;
        private const double FARTHEST_CORNER = 65536.0;

        // How far outside a plane a point still counts as on it.
        private const double ON_PLANE = 0.02;

        private const double SAME_CORNER = 0.05;
        private const double SMALLEST_AREA = 0.25;
        private const int FEWEST_FACES = 4;

        // Two faces are one side when they look the same way, to within this cosine, and one lies on the other's plane.
        private const float SAME_DIRECTION = 0.9999f;

        /// <summary>
        /// The faces as convex polygons, their corners clockwise as seen from outside. A side that only touches the
        /// solid has none. Empty when the sides do not close a solid. The time grows with the square of the sides.
        /// </summary>
        public static IReadOnlyList<Vector3[]> Of(Solid solid)
        {
            var faces = new List<Vector3[]>();
            var kept = new List<SolidSide>();
            foreach (SolidSide side in solid.Sides)
            {
                Vector3[] face = FaceOf(side, solid.Sides);
                if (face == null)
                {
                    continue;
                }

                foreach (Vector3 corner in face)
                {
                    if (Vector3.Abs(corner).Length() > FARTHEST_CORNER)
                    {
                        return Array.Empty<Vector3[]>();
                    }
                }

                // The same side can be there twice, by a rounding apart.
                if (!kept.Exists(other => IsSame(face, side, other)))
                {
                    faces.Add(face);
                    kept.Add(side);
                }
            }

            return faces.Count < FEWEST_FACES ? (IReadOnlyList<Vector3[]>)Array.Empty<Vector3[]>() : faces;
        }

        // Null when nothing of the side is on the solid.
        private static Vector3[] FaceOf(SolidSide side, IReadOnlyList<SolidSide> all)
        {
            List<Corner> polygon = Cover(side);
            foreach (SolidSide other in all)
            {
                if (other.Normal != side.Normal || other.Distance != side.Distance)
                {
                    polygon = CutOff(polygon, other);
                }
            }

            for (int index = polygon.Count - 1; index >= 0 && polygon.Count > 1; index--)
            {
                if ((polygon[index] - polygon[(index + 1) % polygon.Count]).Length < SAME_CORNER)
                {
                    polygon.RemoveAt(index);
                }
            }

            return polygon.Count < 3 || AreaOf(polygon) < SMALLEST_AREA
                ? null : polygon.ConvertAll(corner => corner.ToVector()).ToArray();
        }

        private static bool IsSame(Vector3[] face, SolidSide side, SolidSide other) =>
            Vector3.Dot(side.Normal, other.Normal) > SAME_DIRECTION
            && Array.TrueForAll(face, corner => Math.Abs(Vector3.Dot(other.Normal, corner) - other.Distance) < ON_PLANE);

        // A square on the plane, far wider than the map.
        private static List<Corner> Cover(SolidSide side)
        {
            var normal = new Corner(side.Normal);
            Corner axis = Math.Abs(normal.Z) > 0.9 ? new Corner(1, 0, 0) : new Corner(0, 0, 1);
            Corner across = Corner.Cross(axis, normal);
            across *= WIDEST / across.Length;
            Corner up = Corner.Cross(normal, across);
            Corner middle = normal * side.Distance;
            return new List<Corner>
            {
                middle - across - up, middle - across + up, middle + across + up, middle + across - up,
            };
        }

        // Keeps what of the polygon is on the inner side of the plane.
        private static List<Corner> CutOff(List<Corner> polygon, SolidSide plane)
        {
            var normal = new Corner(plane.Normal);
            var kept = new List<Corner>(polygon.Count + 1);
            for (int index = 0; index < polygon.Count; index++)
            {
                Corner start = polygon[index];
                Corner end = polygon[(index + 1) % polygon.Count];
                double from = Corner.Dot(normal, start) - plane.Distance;
                double to = Corner.Dot(normal, end) - plane.Distance;
                if (from <= ON_PLANE)
                {
                    kept.Add(start);
                }

                if ((from > ON_PLANE && to < -ON_PLANE) || (from < -ON_PLANE && to > ON_PLANE))
                {
                    kept.Add(start + (end - start) * (from / (from - to)));
                }
            }

            return kept;
        }

        private static double AreaOf(List<Corner> polygon)
        {
            var sum = new Corner(0, 0, 0);
            for (int index = 1; index < polygon.Count - 1; index++)
            {
                sum += Corner.Cross(polygon[index] - polygon[0], polygon[index + 1] - polygon[0]);
            }

            return sum.Length / 2;
        }

        // In 64 bits: cutting so wide a square down in 32 would lose whole units.
        private readonly struct Corner
        {
            private readonly double x;
            private readonly double y;

            public Corner(double x, double y, double z)
            {
                this.x = x;
                this.y = y;
                Z = z;
            }

            public Corner(Vector3 from)
                : this(from.X, from.Y, from.Z)
            {
            }

            public double Z { get; }

            public double Length => Math.Sqrt(Dot(this, this));

            public static Corner operator +(Corner a, Corner b) => new Corner(a.x + b.x, a.y + b.y, a.Z + b.Z);

            public static Corner operator -(Corner a, Corner b) => new Corner(a.x - b.x, a.y - b.y, a.Z - b.Z);

            public static Corner operator *(Corner a, double by) => new Corner(a.x * by, a.y * by, a.Z * by);

            public static double Dot(Corner a, Corner b) => a.x * b.x + a.y * b.y + a.Z * b.Z;

            public static Corner Cross(Corner a, Corner b) =>
                new Corner(a.y * b.Z - a.Z * b.y, a.Z * b.x - a.x * b.Z, a.x * b.y - a.y * b.x);

            public Vector3 ToVector() => new Vector3((float)x, (float)y, (float)Z);
        }
    }
}
