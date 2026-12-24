using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Tools.Inspection;

namespace Overdue.Tests
{
    /// <summary>The shapes of the inspection drawing, and what a ray from the eye picks.</summary>
    public sealed class ScenePickerTests
    {
        private static readonly Vector3 EYE = Vector3.Zero;
        private static readonly Vector3 AHEAD = Vector3.UnitX;

        [Test]
        public void SharedEdgesAreDrawnOnce()
        {
            IReadOnlyList<Vector3[]> box = InspectionShapes.BoxFaces(
                InspectionShapes.BoxCorners(Vector3.Zero, new Vector3(8f)));

            Assert.AreEqual(12, InspectionShapes.PolygonEdges(box).Count);
            Assert.AreEqual(12, InspectionShapes.BoxEdges(InspectionShapes.BoxCorners(Vector3.Zero, Vector3.One)).Count);
            Assert.AreEqual(36, InspectionShapes.Triangulate(box).Length);
            Assert.AreEqual(12, InspectionShapes.PolygonEdges(InspectionShapes.Octahedron(Vector3.Zero, 5f)).Count);
        }

        [Test]
        public void ZoneAroundTheEyeTakesNothingFromWhatIsInIt()
        {
            PickTarget zone = Zone(new Vector3(-500f), new Vector3(500f));
            PickTarget thing = Thing(new Vector3(100f, 0f, 0f), 10f);

            Assert.AreEqual(1, Pick(zone, thing));
            // Nor is it under the pointer wherever it points.
            Assert.AreEqual(-1, Pick(zone));
        }

        [Test]
        public void ThingBehindAZonesFaceComesBeforeTheZone()
        {
            PickTarget zone = Zone(new Vector3(50f, -100f, -100f), new Vector3(80f, 100f, 100f));
            PickTarget thing = Thing(new Vector3(200f, 0f, 0f), 10f);

            Assert.AreEqual(1, Pick(zone, thing));
            Assert.AreEqual(0, Pick(zone));
        }

        [Test]
        public void OfZonesTheSmallestIsPointedAt()
        {
            PickTarget large = Zone(new Vector3(50f, -200f, -200f), new Vector3(450f, 200f, 200f));
            PickTarget small = Zone(new Vector3(200f, -40f, -40f), new Vector3(240f, 40f, 40f));

            Assert.AreEqual(1, Pick(large, small));
        }

        [Test]
        public void ZonesEdgeIsPickedLikeAThing()
        {
            // The ray runs along just beside the edge at Y 0.3, which is within the angle at that distance.
            PickTarget zone = Zone(new Vector3(100f, 0.3f, -50f), new Vector3(120f, 90f, 50f));
            PickTarget behind = Thing(new Vector3(300f, 0f, 0f), 10f);

            Assert.AreEqual(0, Pick(zone, behind));
        }

        [Test]
        public void OnlyHighlightedThingsArePickedThroughWalls()
        {
            PickTarget near = Thing(new Vector3(100f, 0f, 0f), 10f);
            PickTarget far = Thing(new Vector3(300f, 0f, 0f), 10f);

            Assert.AreEqual(-1, PickBehindWall(50f, near, far));
            Assert.AreEqual(0, PickBehindWall(200f, near, far));
            far.IsHighlighted = true;
            // Drawn over everything, so also before what is in front of it.
            Assert.AreEqual(1, PickBehindWall(50f, near, far));
            Assert.AreEqual(1, PickBehindWall(200f, near, far));
        }

        [Test]
        public void WhatCannotBePickedIsPassedOver()
        {
            PickTarget near = Thing(new Vector3(100f, 0f, 0f), 10f);
            PickTarget far = Thing(new Vector3(300f, 0f, 0f), 10f);
            near.IsPickable = false;

            Assert.AreEqual(1, Pick(near, far));
        }

        [Test]
        public void TinyThingIsPickedWhenTheRayPassesNearIt()
        {
            // 8 across at 1000 away looks smaller than the limit, and the ray misses it by 6.
            PickTarget tiny = Thing(new Vector3(1000f, 10f, 0f), 4f);
            PickTarget large = Thing(new Vector3(100f, 12f, 0f), 10f);

            Assert.AreEqual(0, Pick(tiny));
            Assert.AreEqual(-1, Pick(large));
        }

        [Test]
        public void OneSidedTrianglesCountOnlyFromTheFront()
        {
            // Facing back along X: seen from the eye the corners run clockwise, Z being up and -Y to the right.
            Vector3[] front =
            {
                new Vector3(100f, 50f, -50f), new Vector3(100f, 0f, 50f), new Vector3(100f, -50f, -50f),
            };
            Vector3[] back = { front[0], front[2], front[1] };

            Assert.AreEqual(0, Pick(Faces(front)));
            Assert.AreEqual(-1, Pick(Faces(back)));
        }

        private static PickTarget Faces(Vector3[] corners)
        {
            (Vector3 mins, Vector3 maxs) = InspectionShapes.Measure(corners);
            PickTarget target = PickTarget.Solid(mins, maxs, () => corners, isOneSided: true);
            target.IsPickable = true;
            return target;
        }

        private static PickTarget Thing(Vector3 centre, float reach)
        {
            var mins = centre - new Vector3(reach);
            var maxs = centre + new Vector3(reach);
            PickTarget target = PickTarget.Solid(
                mins, maxs,
                () => InspectionShapes.Triangulate(
                    InspectionShapes.BoxFaces(InspectionShapes.BoxCorners(mins, maxs))));
            target.IsPickable = true;
            return target;
        }

        private static PickTarget Zone(Vector3 mins, Vector3 maxs)
        {
            Vector3[][] faces =
                InspectionShapes.BoxFaces(InspectionShapes.BoxCorners(mins, maxs)).ToArray();
            PickTarget target = PickTarget.Volume(mins, maxs, faces, InspectionShapes.PolygonEdges(faces));
            target.IsPickable = true;
            return target;
        }

        private static int Pick(params PickTarget[] targets) =>
            new ScenePicker().Pick(EYE, AHEAD, targets, point => false);

        // A wall across the ray at this X.
        private static int PickBehindWall(float wall, params PickTarget[] targets) =>
            new ScenePicker().Pick(EYE, AHEAD, targets, point => point.X > wall);
    }
}
