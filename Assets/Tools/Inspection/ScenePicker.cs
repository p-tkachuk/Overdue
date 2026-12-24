using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// Which thing a ray from the eye points at. The rule, made so that the large boxes of zones do not take the
    /// pointer away from what is inside or behind them:
    /// <list type="number">
    /// <item><description>
    /// Things come first: solid things where they are drawn, volumes where their edges are drawn (within
    /// <see cref="EDGE_TANGENT"/> of the ray), and things that look tiny when the ray passes within
    /// <see cref="TINY_TANGENT"/> of their centre. Highlighted ones are drawn on top of everything, so the nearest
    /// of them wins, walls or not. Otherwise the nearest one that nothing solid hides.
    /// </description></item>
    /// <item><description>
    /// Only then volumes by their faces: a highlighted one before others, and of those the smallest box, so that a
    /// zone inside or behind a large one can still be pointed at. One that is not highlighted must not be hidden
    /// where the ray enters it. A volume whose box holds the eye is never picked by its faces, which would be
    /// under the pointer wherever it points; its edges still pick it.
    /// </description></item>
    /// </list>
    /// One picker serves one caller at a time. It keeps its lists, so picking in every frame allocates nothing once
    /// they have grown, apart from the triangles of things met for the first time.
    /// </summary>
    public sealed class ScenePicker
    {
        /// <summary>How near the ray must pass a volume's edge: the tangent of about 0.4 degrees.</summary>
        public const float EDGE_TANGENT = 0.007f;

        /// <summary>
        /// A solid thing whose box looks smaller than this from the eye, by half its diagonal, is also picked when
        /// the ray passes this near its centre: the tangent of about 0.6 degrees.
        /// </summary>
        public const float TINY_TANGENT = 0.0105f;

        // Room around a box, so that a ray along a flat box is not lost to rounding.
        private const float BOX_MARGIN = 0.1f;

        // How far outside a triangle's edge, as a part of its size, a ray still meets it.
        private const float TRIANGLE_TOLERANCE = 1e-5f;

        private static readonly Comparison<Hit> NEAREST_FIRST = (a, b) =>
            a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Target.CompareTo(b.Target);

        private static readonly Comparison<Hit> SMALLEST_FIRST = (a, b) =>
            a.Size != b.Size ? a.Size.CompareTo(b.Size) : NEAREST_FIRST(a, b);

        private readonly List<Hit> highlightedThings = new List<Hit>();
        private readonly List<Hit> otherThings = new List<Hit>();
        private readonly List<Hit> highlightedVolumes = new List<Hit>();
        private readonly List<Hit> otherVolumes = new List<Hit>();

        /// <summary>The index of the target the ray points at, or -1.</summary>
        /// <param name="direction">Of any length above 0.</param>
        /// <param name="isOutOfSight">
        /// Whether something solid stands between the eye and a point. It is asked in order of preference and only
        /// about targets that are not highlighted, until one is in sight.
        /// </param>
        /// <remarks>
        /// Linear in the targets, plus the triangles and edges of those whose boxes the ray meets, plus sorting
        /// what it meets.
        /// </remarks>
        public int Pick(
            Vector3 eye, Vector3 direction, IReadOnlyList<PickTarget> targets, Func<Vector3, bool> isOutOfSight)
        {
            float length = direction.Length();
            if (!(length > 0f) || !float.IsFinite(length))
            {
                return -1;
            }

            direction /= length;
            highlightedThings.Clear();
            otherThings.Clear();
            highlightedVolumes.Clear();
            otherVolumes.Clear();
            for (int index = 0; index < targets.Count; index++)
            {
                PickTarget target = targets[index];
                if (!target.IsPickable)
                {
                    continue;
                }

                List<Hit> things = target.IsHighlighted ? highlightedThings : otherThings;
                if (target.IsVolume)
                {
                    if (TryHitEdges(eye, direction, target, out float along, out Vector3 point))
                    {
                        things.Add(new Hit(index, along, point, 0f));
                    }

                    if (!Holds(target, eye)
                        && RayShapes.TryHitFaces(eye, direction, target.Faces, out float distance))
                    {
                        (target.IsHighlighted ? highlightedVolumes : otherVolumes).Add(
                            new Hit(index, distance, eye + direction * distance, MeasureSize(target)));
                    }
                }
                else if (TryHitSolid(eye, direction, target, out float hit))
                {
                    things.Add(new Hit(index, hit, eye + direction * hit, 0f));
                }
                else if (TryHitTiny(eye, direction, target, out float along))
                {
                    things.Add(new Hit(index, along, (target.Mins + target.Maxs) * 0.5f, 0f));
                }
            }

            int picked = First(highlightedThings, NEAREST_FIRST, null);
            if (picked < 0)
            {
                picked = First(otherThings, NEAREST_FIRST, isOutOfSight);
            }

            if (picked < 0)
            {
                picked = First(highlightedVolumes, SMALLEST_FIRST, null);
            }

            return picked < 0 ? First(otherVolumes, SMALLEST_FIRST, isOutOfSight) : picked;
        }

        // The best of the hits that is in sight; every one counts as in sight when nothing is asked.
        private static int First(List<Hit> hits, Comparison<Hit> order, Func<Vector3, bool> isOutOfSight)
        {
            hits.Sort(order);
            foreach (Hit hit in hits)
            {
                if (isOutOfSight == null || !isOutOfSight(hit.Point))
                {
                    return hit.Target;
                }
            }

            return -1;
        }

        private static bool Holds(PickTarget target, Vector3 point) =>
            point.X >= target.Mins.X && point.X <= target.Maxs.X
            && point.Y >= target.Mins.Y && point.Y <= target.Maxs.Y
            && point.Z >= target.Mins.Z && point.Z <= target.Maxs.Z;

        // The volume of its box. A flat box counts as one unit thick, so that flat zones still compare by area.
        private static float MeasureSize(PickTarget target)
        {
            Vector3 extent = Vector3.Max(target.Maxs - target.Mins, Vector3.One);
            return extent.X * extent.Y * extent.Z;
        }

        private static bool TryHitSolid(Vector3 eye, Vector3 direction, PickTarget target, out float distance)
        {
            distance = float.PositiveInfinity;
            var margin = new Vector3(BOX_MARGIN);
            if (!RayShapes.TryHitBox(eye, direction, target.Mins - margin, target.Maxs + margin, out _, out _))
            {
                return false;
            }

            Vector3[] corners = target.Triangles;
            for (int first = 0; first + 2 < corners.Length; first += 3)
            {
                if (TryHitTriangle(
                    eye, direction, corners[first], corners[first + 1], corners[first + 2], target.IsOneSided,
                    out float hit) && hit < distance)
                {
                    distance = hit;
                }
            }

            return !float.IsPositiveInfinity(distance);
        }

        // Möller and Trumbore. With corners clockwise seen from the front, a ray against the front has a negative
        // determinant.
        private static bool TryHitTriangle(
            Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, bool isOneSided, out float distance)
        {
            distance = 0f;
            Vector3 first = b - a;
            Vector3 second = c - a;
            Vector3 across = Vector3.Cross(direction, second);
            float determinant = Vector3.Dot(first, across);
            if (isOneSided ? !(determinant < -1e-8f) : !(Math.Abs(determinant) > 1e-8f))
            {
                return false;
            }

            float inverse = 1f / determinant;
            Vector3 toOrigin = origin - a;
            float u = Vector3.Dot(toOrigin, across) * inverse;
            if (u < -TRIANGLE_TOLERANCE || u > 1f + TRIANGLE_TOLERANCE)
            {
                return false;
            }

            Vector3 turned = Vector3.Cross(toOrigin, first);
            float v = Vector3.Dot(direction, turned) * inverse;
            if (v < -TRIANGLE_TOLERANCE || u + v > 1f + TRIANGLE_TOLERANCE)
            {
                return false;
            }

            distance = Vector3.Dot(second, turned) * inverse;
            return distance >= 0f;
        }

        private static bool TryHitTiny(Vector3 eye, Vector3 direction, PickTarget target, out float along)
        {
            Vector3 toCentre = (target.Mins + target.Maxs) * 0.5f - eye;
            along = Vector3.Dot(toCentre, direction);
            float halfDiagonal = (target.Maxs - target.Mins).Length() * 0.5f;
            return along > 0f && halfDiagonal < TINY_TANGENT * toCentre.Length()
                && (toCentre - direction * along).Length() <= TINY_TANGENT * along;
        }

        // The nearest place along the ray where it passes close enough to one of the edges.
        private static bool TryHitEdges(
            Vector3 eye, Vector3 direction, PickTarget target, out float along, out Vector3 point)
        {
            along = float.PositiveInfinity;
            point = default;
            // No edge is farther from the eye than the box's farthest corner, so none can be passed by more than
            // this and still count.
            Vector3 farthest = Vector3.Max(Vector3.Abs(target.Mins - eye), Vector3.Abs(target.Maxs - eye));
            var margin = new Vector3(EDGE_TANGENT * farthest.Length() + BOX_MARGIN);
            if (!RayShapes.TryHitBox(eye, direction, target.Mins - margin, target.Maxs + margin, out _, out _))
            {
                return false;
            }

            foreach ((Vector3 start, Vector3 end) in target.Edges)
            {
                // The ends as well: far along an edge that runs away from the eye, more room counts.
                Consider(eye, direction, FindNearest(eye, direction, start, end), ref along, ref point);
                Consider(eye, direction, start, ref along, ref point);
                Consider(eye, direction, end, ref along, ref point);
            }

            return !float.IsPositiveInfinity(along);
        }

        private static void Consider(
            Vector3 eye, Vector3 direction, Vector3 onEdge, ref float along, ref Vector3 point)
        {
            float distance = Vector3.Dot(onEdge - eye, direction);
            if (distance > 0f && distance < along
                && (onEdge - eye - direction * distance).Length() <= EDGE_TANGENT * distance)
            {
                along = distance;
                point = onEdge;
            }
        }

        // The point of the segment nearest to the line of the ray, whose direction has length 1.
        private static Vector3 FindNearest(Vector3 eye, Vector3 direction, Vector3 start, Vector3 end)
        {
            Vector3 edge = end - start;
            Vector3 offset = start - eye;
            // Both with the part along the ray taken away.
            Vector3 edgeAcross = edge - direction * Vector3.Dot(edge, direction);
            Vector3 offsetAcross = offset - direction * Vector3.Dot(offset, direction);
            float squared = edgeAcross.LengthSquared();
            float part = squared > 1e-6f ? -Vector3.Dot(offsetAcross, edgeAcross) / squared : 0f;
            return start + edge * Math.Clamp(part, 0f, 1f);
        }

        private readonly struct Hit
        {
            public Hit(int target, float distance, Vector3 point, float size)
            {
                Target = target;
                Distance = distance;
                Point = point;
                Size = size;
            }

            public int Target { get; }
            public float Distance { get; }

            /// <summary>What must be in sight for the hit to count.</summary>
            public Vector3 Point { get; }

            /// <summary>How large a volume is.</summary>
            public float Size { get; }
        }
    }
}
