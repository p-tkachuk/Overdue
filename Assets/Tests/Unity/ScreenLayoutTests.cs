using NUnit.Framework;
using Overdue.Tools.Interface;
using UnityEngine;

namespace Overdue.Tests
{
    /// <summary>Where markers, their labels and a tooltip go on the screen.</summary>
    public sealed class ScreenLayoutTests
    {
        private static readonly Rect SCREEN = new Rect(0f, 0f, 1000f, 600f);

        [TestCase(500f, 300f, 5f, true)]
        [TestCase(500f, 300f, -5f, false)]
        [TestCase(1200f, 300f, 5f, false)]
        [TestCase(500f, -1f, 5f, false)]
        public void InViewMeansOnTheScreenAndInFront(float x, float y, float depth, bool expected) =>
            Assert.AreEqual(expected, ScreenLayout.IsInView(new Vector3(x, y, depth), 0.05f, SCREEN));

        [TestCase(10f, 0f, 1f, 990f, 300f)]
        [TestCase(-10f, 0f, 1f, 10f, 300f)]
        [TestCase(0f, 5f, -3f, 500f, 590f)]
        [TestCase(0f, 0f, -3f, 500f, 10f)]
        [TestCase(-1f, 0f, -30f, 10f, 300f)]
        public void EdgePointLiesOnTheRimTowardsTheThing(float x, float y, float z, float edgeX, float edgeY)
        {
            Vector2 edge = ScreenLayout.EdgePoint(new Vector3(x, y, z), SCREEN, 10f);

            Assert.AreEqual(edgeX, edge.x, 0.01f);
            Assert.AreEqual(edgeY, edge.y, 0.01f);
        }

        [Test]
        public void RimPlacesCloseTogetherShareABucket()
        {
            int first = ScreenLayout.EdgeBucket(new Vector2(10f, 300f), 44f);

            Assert.AreEqual(first, ScreenLayout.EdgeBucket(new Vector2(10f, 302f), 44f));
            Assert.AreNotEqual(first, ScreenLayout.EdgeBucket(new Vector2(10f, 400f), 44f));
            Assert.AreNotEqual(first, ScreenLayout.EdgeBucket(new Vector2(990f, 300f), 44f));
        }

        [Test]
        public void TheMarkerNearestThePointerIsUnderIt()
        {
            var points = new[]
            {
                new MarkerPoint(0, new Vector2(108f, 100f), 1f),
                new MarkerPoint(1, new Vector2(103f, 100f), 50f),
            };

            Assert.AreEqual(1, ScreenLayout.FindUnder(points, new Vector2(100f, 100f), 10f));
        }

        [Test]
        public void OfMarkersOnOneSpotTheOneNearestTheCameraIsUnderThePointer()
        {
            var points = new[]
            {
                new MarkerPoint(0, new Vector2(100f, 100f), 50f),
                new MarkerPoint(1, new Vector2(100.5f, 100f), 2f),
                new MarkerPoint(2, new Vector2(100f, 100.4f), 9f),
            };

            Assert.AreEqual(1, ScreenLayout.FindUnder(points, new Vector2(100f, 100f), 10f));
        }

        [Test]
        public void NoMarkerIsUnderAPointerFarFromAll()
        {
            var points = new[] { new MarkerPoint(0, new Vector2(100f, 100f), 1f) };

            Assert.AreEqual(-1, ScreenLayout.FindUnder(points, new Vector2(100f, 111f), 10f));
        }

        [Test]
        public void MarkersBeyondTheCountAreNotLookedAt()
        {
            var points = new[]
            {
                new MarkerPoint(0, new Vector2(500f, 100f), 1f),
                new MarkerPoint(1, new Vector2(100f, 100f), 2f),
            };

            Assert.AreEqual(-1, ScreenLayout.FindUnder(points, new Vector2(100f, 100f), 10f, 1));
        }

        [TestCase(3.44f, "3.4 m")]
        [TestCase(25.6f, "26 m")]
        public void DistancesShowDecimalsOnlyWhenNear(float meters, string expected) =>
            Assert.AreEqual(expected, ScreenLayout.DistanceText(meters));

        [TestCase(500f, 300f)]
        [TestCase(990f, 300f)]
        [TestCase(500f, 5f)]
        [TestCase(995f, 595f)]
        [TestCase(0f, 0f)]
        public void TooltipStaysOnTheScreenAndOffThePointer(float x, float y)
        {
            var size = new Vector2(300f, 200f);
            var pointer = new Vector2(x, y);

            Vector2 topLeft = ScreenLayout.PlaceTooltip(pointer, size, SCREEN.size, new Vector2(20f, 20f));

            var area = new Rect(topLeft.x, topLeft.y - size.y, size.x, size.y);
            Assert.That(area.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(area.xMax, Is.LessThanOrEqualTo(SCREEN.width));
            Assert.That(area.yMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(area.yMax, Is.LessThanOrEqualTo(SCREEN.height));
            Assert.IsFalse(area.Contains(pointer), "the tooltip covers the pointer");
        }

        [Test]
        public void ALabelThatWouldCoverAnotherGoesToTheOtherSide()
        {
            var placer = new LabelPlacer(10, 20f, 8f);
            placer.Reset(SCREEN);

            Assert.IsTrue(placer.TryPlace(new Vector2(500f, 300f), 100f, out Rect first));
            Assert.IsTrue(placer.TryPlace(new Vector2(500f, 305f), 100f, out Rect second));

            Assert.AreEqual(508f, first.xMin, 0.01f);
            Assert.AreEqual(492f, second.xMax, 0.01f);
            Assert.IsFalse(placer.TryPlace(new Vector2(500f, 302f), 100f, out _));
            Assert.AreEqual(2, placer.Count);
        }

        [Test]
        public void LabelsStayOffBlockedAreasAndOnTheScreen()
        {
            var placer = new LabelPlacer(10, 20f, 8f);
            placer.Reset(SCREEN);
            placer.Block(new Rect(0f, 0f, 400f, 600f));

            Assert.IsTrue(placer.TryPlace(new Vector2(980f, 300f), 100f, out Rect atRightEdge));
            Assert.IsFalse(placer.TryPlace(new Vector2(250f, 100f), 100f, out _));
            Assert.IsFalse(placer.TryPlace(new Vector2(700f, 598f), 100f, out _));

            Assert.AreEqual(972f, atRightEdge.xMax, 0.01f);
            Assert.AreEqual(1, placer.Count);
        }

        [Test]
        public void OnlySoManyLabelsArePlaced()
        {
            var placer = new LabelPlacer(2, 20f, 8f);
            placer.Reset(SCREEN);
            placer.Block(new Rect(900f, 0f, 100f, 100f));

            Assert.IsTrue(placer.TryPlace(new Vector2(100f, 100f), 50f, out _));
            Assert.IsTrue(placer.TryPlace(new Vector2(100f, 200f), 50f, out _));
            Assert.IsFalse(placer.TryPlace(new Vector2(100f, 300f), 50f, out _));
            Assert.IsTrue(placer.IsFull);

            placer.Reset(SCREEN);
            Assert.AreEqual(0, placer.Count);
        }
    }
}
