using System;
using System.Collections.Generic;
using static Overdue.Collision.Vector3d;

namespace Overdue.Collision
{
    /// <summary>
    /// Finds the corners of a solid from its sides. Any two sides that are not parallel meet in a line. What the other
    /// sides leave of that line is an edge of the solid, and its ends are corners.
    ///
    /// The sides are taken exactly as they are, also those that look almost the same way: the farther they go on, the
    /// farther they part, and only the inner one of them ends the solid.
    /// </summary>
    internal static class CornerFinder
    {
        // The square of the sine of the angle below which two sides count as parallel. Directions in single precision
        // that differ at all are farther apart.
        private const double PARALLEL = 1e-16;

        // What double precision may be wrong by, and more.
        private const double ROUNDING = 1e-5;

        // Corners that lie as near to each other as this, squared, are one.
        private const double SAME = 1e-6;

        public static IReadOnlyList<Vector3d> Find(FlatSide[] sides)
        {
            var corners = new List<Vector3d>();
            for (int first = 0; first < sides.Length; first++)
            {
                for (int second = first + 1; second < sides.Length; second++)
                {
                    AddEdge(sides, sides[first], sides[second], corners);
                }
            }

            return corners.ToArray();
        }

        private static void AddEdge(FlatSide[] sides, in FlatSide first, in FlatSide second, List<Vector3d> corners)
        {
            Vector3d along = Cross(first.Normal, second.Normal);
            double square = Dot(along, along);
            if (square < PARALLEL)
            {
                return;
            }

            // The place on both sides that is nearest to zero.
            Vector3d place = (Cross(second.Normal, along) * first.Distance
                + Cross(along, first.Normal) * second.Distance) * (1 / square);
            along *= 1 / Math.Sqrt(square);
            double start = -SolidShape.WITHOUT_END;
            double end = SolidShape.WITHOUT_END;
            foreach (FlatSide side in sides)
            {
                double before = Dot(side.Normal, place) - side.Distance;
                double rise = Dot(side.Normal, along);
                if (rise * rise < PARALLEL)
                {
                    if (before > ROUNDING)
                    {
                        return;
                    }
                }
                else if (rise > 0)
                {
                    end = Math.Min(end, -before / rise);
                }
                else
                {
                    start = Math.Max(start, -before / rise);
                }
            }

            if (start <= end + ROUNDING)
            {
                AddNew(place + along * start, corners);
                AddNew(place + along * end, corners);
            }
        }

        private static void AddNew(in Vector3d corner, List<Vector3d> corners)
        {
            foreach (Vector3d other in corners)
            {
                Vector3d apart = corner - other;
                if (Dot(apart, apart) < SAME)
                {
                    return;
                }
            }

            corners.Add(corner);
        }
    }
}
