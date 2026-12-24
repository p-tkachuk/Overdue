using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Basics;

namespace Overdue.Tests
{
    /// <summary>Rays against boxes and polygons.</summary>
    public sealed class RayShapesTests
    {
        private const float TOLERANCE = 0.001f;

        private static readonly Vector3 DOWN = new Vector3(0, 0, -1);

        [Test]
        public void ARayEntersAndLeavesABox()
        {
            Assert.IsTrue(RayShapes.TryHitBox(
                new Vector3(-10, 1, 1), new Vector3(5, 0, 0), Vector3.Zero, new Vector3(4), out float enter,
                out float leave));

            Assert.AreEqual(10f, enter, TOLERANCE);
            Assert.AreEqual(14f, leave, TOLERANCE);
        }

        [Test]
        public void FromInsideABoxItIsEnteredAtOnce()
        {
            Assert.IsTrue(RayShapes.TryHitBox(
                new Vector3(1), Vector3.UnitY, Vector3.Zero, new Vector3(4), out float enter, out float leave));

            Assert.AreEqual(0f, enter, TOLERANCE);
            Assert.AreEqual(3f, leave, TOLERANCE);
        }

        [TestCase(-10f, 1f, -1f, 0f)]
        [TestCase(-10f, 9f, 1f, 0f)]
        [TestCase(-10f, 1f, 1f, 1f)]
        [TestCase(-10f, 1f, 0f, 0f)]
        public void ARayCanMissABox(float x, float y, float directionX, float directionY)
        {
            Assert.IsFalse(RayShapes.TryHitBox(
                new Vector3(x, y, 1), new Vector3(directionX, directionY, 0), Vector3.Zero, new Vector3(4), out _,
                out _));
        }

        [Test]
        public void APolygonIsHitFromEitherSideAndOnlyInsideItsEdges()
        {
            Vector3[] square = Square(0);

            Assert.IsTrue(RayShapes.TryHitPolygon(new Vector3(8, 8, 5), DOWN, square, out float above));
            Vector3[] turned = square.Reverse().ToArray();
            Assert.IsTrue(RayShapes.TryHitPolygon(new Vector3(8, 8, -7), -DOWN, turned, out float below));
            Assert.IsFalse(RayShapes.TryHitPolygon(new Vector3(80, 8, 5), DOWN, square, out _));
            Assert.IsFalse(RayShapes.TryHitPolygon(new Vector3(8, 8, 5), -DOWN, square, out _));
            Assert.IsFalse(RayShapes.TryHitPolygon(new Vector3(8, 8, 0), Vector3.UnitX, square, out _));
            Assert.AreEqual(5f, above, TOLERANCE);
            Assert.AreEqual(7f, below, TOLERANCE);
        }

        [Test]
        public void TheNearestOfSeveralFacesCounts()
        {
            var faces = new[] { Square(0), Square(10) };

            Assert.IsTrue(RayShapes.TryHitFaces(new Vector3(8, 8, 4), DOWN, faces, out float distance));

            Assert.AreEqual(4f, distance, TOLERANCE);
            Assert.IsFalse(RayShapes.TryHitFaces(new Vector3(80, 8, 4), DOWN, faces, out _));
        }

        // A 16-unit square facing up, its corners clockwise seen from above.
        private static Vector3[] Square(float height) => new[]
        {
            new Vector3(0, 0, height), new Vector3(0, 16, height),
            new Vector3(16, 16, height), new Vector3(16, 0, height),
        };
    }
}
