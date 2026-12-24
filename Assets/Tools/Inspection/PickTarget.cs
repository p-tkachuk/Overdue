using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Tools.Inspection
{
    /// <summary>What of one thing a ray can meet, for <see cref="ScenePicker"/>. In map space.</summary>
    public sealed class PickTarget
    {
        private readonly Func<Vector3[]> findTriangles;
        private Vector3[] triangles;

        private PickTarget(
            Vector3 mins,
            Vector3 maxs,
            Func<Vector3[]> findTriangles,
            bool isOneSided,
            IReadOnlyList<Vector3[]> faces,
            IReadOnlyList<(Vector3 Start, Vector3 End)> edges)
        {
            Mins = mins;
            Maxs = maxs;
            this.findTriangles = findTriangles;
            IsOneSided = isOneSided;
            Faces = faces;
            Edges = edges;
        }

        /// <summary>A thing that is picked where it is drawn: a model, a part of the map, a marker.</summary>
        /// <param name="mins">The lowest corner of the box around the triangles.</param>
        /// <param name="maxs">The highest corner.</param>
        /// <param name="findTriangles">
        /// Gives three corners a triangle. It is asked once, and only when a ray first meets the box.
        /// </param>
        /// <param name="isOneSided">
        /// Only fronts count, seen from which the corners run clockwise, as in the map's own faces.
        /// </param>
        public static PickTarget Solid(
            Vector3 mins, Vector3 maxs, Func<Vector3[]> findTriangles, bool isOneSided = false) =>
            new PickTarget(mins, maxs, findTriangles, isOneSided, null, null);

        /// <summary>
        /// An invisible thing that takes up room, such as a zone. Its edges are picked like a solid thing; its faces
        /// only when nothing else is under the pointer.
        /// </summary>
        /// <param name="faces">Convex polygons, met from either side.</param>
        /// <param name="edges">The edges that are drawn.</param>
        public static PickTarget Volume(
            Vector3 mins,
            Vector3 maxs,
            IReadOnlyList<Vector3[]> faces,
            IReadOnlyList<(Vector3 Start, Vector3 End)> edges) =>
            new PickTarget(mins, maxs, null, false, faces, edges);

        /// <summary>The lowest corner of the box around it.</summary>
        public Vector3 Mins { get; }

        /// <summary>The highest corner.</summary>
        public Vector3 Maxs { get; }

        public bool IsVolume => findTriangles == null;

        public bool IsOneSided { get; }

        /// <summary>A volume's faces; null for a solid thing.</summary>
        public IReadOnlyList<Vector3[]> Faces { get; }

        /// <summary>A volume's edges; null for a solid thing.</summary>
        public IReadOnlyList<(Vector3 Start, Vector3 End)> Edges { get; }

        /// <summary>A solid thing's corners, three a triangle.</summary>
        public Vector3[] Triangles => triangles ??= findTriangles();

        /// <summary>Whether it can be picked at all.</summary>
        public bool IsPickable { get; set; }

        /// <summary>Whether it is drawn through walls, and so can be picked through them.</summary>
        public bool IsHighlighted { get; set; }
    }
}
