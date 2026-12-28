using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// A shape of the map that never changes, and stands where its entity does: the faces of a door, a zone, a fog or a
    /// wall that is not seen.
    /// </summary>
    internal sealed class StandingShape : ItemShape
    {
        private readonly bool isVolume;

        // As the map has them. The corners are three a triangle.
        private readonly IReadOnlyList<Vector3[]> faces;
        private readonly Vector3[] corners;
        private readonly IReadOnlyList<(Vector3 Start, Vector3 End)> edges;

        private Vector3 place;
        private Vector3 angles;
        private Matrix4x4 stand = Matrix4x4.Identity;
        private IReadOnlyList<(Vector3 Start, Vector3 End)> standingEdges;

        private StandingShape(
            SceneItem item, bool isVolume, IReadOnlyList<Vector3[]> faces, bool isBoxed)
            : base(item)
        {
            this.isVolume = isVolume;
            this.faces = faces;
            corners = InspectionShapes.Triangulate(faces);
            if (isBoxed)
            {
                (Vector3 lowest, Vector3 highest) = InspectionShapes.Measure(corners);
                edges = InspectionShapes.BoxEdges(InspectionShapes.BoxCorners(lowest, highest));
            }
            else
            {
                edges = InspectionShapes.PolygonEdges(faces);
            }

            Stand();
        }

        public override IReadOnlyList<(Vector3 Start, Vector3 End)> Edges => standingEdges ??= Move(edges);

        /// <summary>The faces of a body that the game draws, with the edges of their box.</summary>
        public static StandingShape OfBody(SceneItem item, IReadOnlyList<Vector3[]> faces) =>
            new StandingShape(item, false, faces, true);

        /// <summary>What takes up room and is not solid to the pointer.</summary>
        /// <param name="isBoxed">Whether it has the edges of its box: those of a fog's triangles cross its faces.</param>
        public static StandingShape OfVolume(SceneItem item, bool isBoxed) =>
            new StandingShape(item, true, item.Faces, isBoxed);

        public override bool Follow(float share)
        {
            if (Item.Entity == null)
            {
                return false;
            }

            Vector3 at = OnItsWay.PlaceOf(Item.Entity, share);
            Vector3 turned = OnItsWay.AnglesOf(Item.Entity, share);
            if (at == place && turned == angles)
            {
                return false;
            }

            place = at;
            angles = turned;
            stand = Matrix4x4.CreateFromQuaternion(OnItsWay.ToTurn(turned)) * Matrix4x4.CreateTranslation(at);
            Stand();
            return true;
        }

        public override void AddTriangles(TriangleList into) => Add(Move(corners), into);

        private void Stand()
        {
            standingEdges = null;
            Vector3[] moved = Move(corners);
            (Vector3 lowest, Vector3 highest) = InspectionShapes.Measure(moved);

            // Only fronts of what the map draws are seen.
            Aim(isVolume
                ? PickTarget.Volume(lowest, highest, stand.IsIdentity ? faces : MoveFaces(), Edges)
                : PickTarget.Solid(lowest, highest, () => moved, isOneSided: true));
        }

        private Vector3[] Move(Vector3[] places) => stand.IsIdentity
            ? places : Array.ConvertAll(places, corner => Vector3.Transform(corner, stand));

        private IReadOnlyList<Vector3[]> MoveFaces()
        {
            var moved = new Vector3[faces.Count][];
            for (int face = 0; face < moved.Length; face++)
            {
                moved[face] = Move(faces[face]);
            }

            return moved;
        }

        private IReadOnlyList<(Vector3, Vector3)> Move(IReadOnlyList<(Vector3 Start, Vector3 End)> lines)
        {
            if (stand.IsIdentity)
            {
                return lines;
            }

            var moved = new (Vector3, Vector3)[lines.Count];
            for (int line = 0; line < moved.Length; line++)
            {
                moved[line] = (Vector3.Transform(lines[line].Start, stand), Vector3.Transform(lines[line].End, stand));
            }

            return moved;
        }
    }
}
