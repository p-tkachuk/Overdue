using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Basics
{
    /// <summary>
    /// Where a ray meets simple shapes. A ray is an origin and a direction of any length above 0; distances are
    /// in the units of the points, along the ray. A ray with a direction of no length, or with numbers that are not
    /// finite, meets nothing.
    /// </summary>
    public static class RayShapes
    {
        // How little a ray may run towards a polygon's plane before it counts as running along it.
        private const float PARALLEL = 1e-7f;

        // How far outside an edge a point still counts as on the polygon, so that no ray slips between neighbours.
        private const float EDGE_TOLERANCE = 0.01f;

        /// <summary>Where a ray is inside a box that keeps to the axes.</summary>
        /// <param name="enter">How far along the ray the box starts; 0 when the origin is inside it.</param>
        /// <param name="leave">How far along the ray the box ends.</param>
        /// <returns>False when the ray misses the box, or the box lies wholly behind the origin.</returns>
        public static bool TryHitBox(
            Vector3 origin, Vector3 direction, Vector3 mins, Vector3 maxs, out float enter, out float leave)
        {
            enter = 0f;
            leave = float.PositiveInfinity;
            if (!TryNormalize(ref direction) || !IsFinite(origin))
            {
                return false;
            }

            return ClipToSlab(origin.X, direction.X, mins.X, maxs.X, ref enter, ref leave)
                && ClipToSlab(origin.Y, direction.Y, mins.Y, maxs.Y, ref enter, ref leave)
                && ClipToSlab(origin.Z, direction.Z, mins.Z, maxs.Z, ref enter, ref leave);
        }

        /// <summary>Where a ray goes through a flat convex polygon, from either side.</summary>
        /// <param name="polygon">The corners in order, either way round.</param>
        public static bool TryHitPolygon(
            Vector3 origin, Vector3 direction, IReadOnlyList<Vector3> polygon, out float distance)
        {
            distance = float.PositiveInfinity;
            return TryNormalize(ref direction) && IsFinite(origin)
                && HitPolygon(origin, direction, polygon, out distance);
        }

        /// <summary>
        /// The nearest of the polygons that a ray goes through, from either side: for a ray that starts inside a
        /// solid made of them, the one it leaves through. Linear in the corners.
        /// </summary>
        /// <param name="faces">Convex polygons.</param>
        public static bool TryHitFaces(
            Vector3 origin, Vector3 direction, IReadOnlyList<Vector3[]> faces, out float distance)
        {
            distance = float.PositiveInfinity;
            if (!TryNormalize(ref direction) || !IsFinite(origin))
            {
                return false;
            }

            for (int face = 0; face < faces.Count; face++)
            {
                if (HitPolygon(origin, direction, faces[face], out float hit) && hit < distance)
                {
                    distance = hit;
                }
            }

            return !float.IsPositiveInfinity(distance);
        }

        private static bool IsFinite(Vector3 vector) =>
            float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z);

        private static bool TryNormalize(ref Vector3 direction)
        {
            float length = direction.Length();
            if (!(length > 0f) || !float.IsFinite(length))
            {
                return false;
            }

            direction /= length;
            return true;
        }

        private static bool ClipToSlab(
            float origin, float direction, float low, float high, ref float enter, ref float leave)
        {
            if (direction == 0f)
            {
                return origin >= low && origin <= high;
            }

            float first = (low - origin) / direction;
            float second = (high - origin) / direction;
            if (first > second)
            {
                (first, second) = (second, first);
            }

            enter = Math.Max(enter, first);
            leave = Math.Min(leave, second);
            return enter <= leave;
        }

        // The direction has length 1.
        private static bool HitPolygon(
            Vector3 origin, Vector3 direction, IReadOnlyList<Vector3> polygon, out float distance)
        {
            distance = float.PositiveInfinity;
            if (polygon.Count < 3)
            {
                return false;
            }

            // Newell's method: sound also when the first corners lie on one line.
            Vector3 normal = Vector3.Zero;
            for (int corner = 0; corner < polygon.Count; corner++)
            {
                normal += Vector3.Cross(
                    polygon[corner] - polygon[0], polygon[(corner + 1) % polygon.Count] - polygon[0]);
            }

            if (!TryNormalize(ref normal))
            {
                return false;
            }

            float towards = Vector3.Dot(normal, direction);
            if (Math.Abs(towards) < PARALLEL)
            {
                return false;
            }

            float along = Vector3.Dot(normal, polygon[0] - origin) / towards;
            if (!(along >= 0f))
            {
                return false;
            }

            Vector3 point = origin + direction * along;
            for (int corner = 0; corner < polygon.Count; corner++)
            {
                Vector3 start = polygon[corner];
                Vector3 edge = polygon[(corner + 1) % polygon.Count] - start;
                // Points to the polygon's side of the edge, by the way the corners run round the normal.
                Vector3 inward = Vector3.Cross(normal, edge);
                float length = inward.Length();
                if (length > 0f && Vector3.Dot(inward, point - start) < -EDGE_TOLERANCE * length)
                {
                    return false;
                }
            }

            distance = along;
            return true;
        }
    }
}
