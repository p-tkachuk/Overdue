using System.Collections.Generic;
using System.Numerics;
using Overdue.Unity.Space;

namespace Overdue.Tools.Inspection
{
    /// <summary>A small marker for a thing without a shape, such as a light.</summary>
    internal sealed class PointShape : ItemShape
    {
        // From its middle to its corners, in map units.
        private const float RADIUS = 5f;

        private Vector3 place;
        private Vector3[] corners;
        private IReadOnlyList<(Vector3 Start, Vector3 End)> edges;

        public PointShape(SceneItem item)
            : base(item)
        {
            Stand(item.Entity?.Place ?? item.Place);
        }

        public override IReadOnlyList<(Vector3 Start, Vector3 End)> Edges => edges;

        public override bool Follow(float share)
        {
            Vector3 at = Item.Entity == null ? place : OnItsWay.PlaceOf(Item.Entity, share);
            if (at == place)
            {
                return false;
            }

            Stand(at);
            return true;
        }

        public override void AddTriangles(TriangleList into)
        {
            foreach (Vector3 corner in corners)
            {
                // The normal goes outwards from the middle, for the rim.
                into.Add(
                    MapSpace.ToUnityPosition(corner),
                    MapSpace.ToUnityDirection(Vector3.Normalize(corner - place)));
            }
        }

        private void Stand(Vector3 at)
        {
            place = at;
            IReadOnlyList<Vector3[]> faces = InspectionShapes.Octahedron(at, RADIUS);
            Vector3[] triangles = corners = InspectionShapes.Triangulate(faces);
            edges = InspectionShapes.PolygonEdges(faces);
            var reach = new Vector3(RADIUS);
            Aim(PickTarget.Solid(at - reach, at + reach, () => triangles));
        }
    }
}
