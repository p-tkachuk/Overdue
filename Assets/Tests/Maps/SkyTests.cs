using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Which part of the sky shows through the windows of a map. The eye is at 0, 0, 0 if nothing else is said.</summary>
    public sealed class SkyTests
    {
        private const uint SKY = 0x4;
        private const float REACH = 4600;
        private const float INSET = 1f / 512;

        private static readonly Plane[] NO_SIDES = new Plane[0];
        private static readonly Sky STILL = new Sky(new string[0], 0, Vector3.Zero);
        private static readonly Sky TURNS = new Sky(new string[0], -2, new Vector3(0, 1, 1));

        [Test]
        public void ThePieceIsWhatTheWindowCoversOfTheSide()
        {
            // 100 units ahead along X, from -50 to 25 along Y and from -20 to 50 along Z.
            SkyPiece piece = Look(NO_SIDES, STILL, Wall(100, -50, 25, -20, 50)).Single();

            Assert.That(piece.Side, Is.EqualTo(0));
            // Right on the picture is -Y, and its top is +Z.
            AssertCorners(piece,
                (new Vector3(1, 0.25f, 0.5f), new Vector2(0.375f, 0.25f)),
                (new Vector3(1, -0.5f, 0.5f), new Vector2(0.75f, 0.25f)),
                (new Vector3(1, -0.5f, -0.2f), new Vector2(0.75f, 0.6f)),
                (new Vector3(1, 0.25f, -0.2f), new Vector2(0.375f, 0.6f)));
        }

        [TestCase(0, 1, 0, 0, 0, -1, 0, 0, 0, 1)]
        [TestCase(1, 0, 1, 0, 1, 0, 0, 0, 0, 1)]
        [TestCase(2, -1, 0, 0, 0, 1, 0, 0, 0, 1)]
        [TestCase(3, 0, -1, 0, -1, 0, 0, 0, 0, 1)]
        [TestCase(4, 0, 0, 1, 0, -1, 0, -1, 0, 0)]
        [TestCase(5, 0, 0, -1, 0, -1, 0, 1, 0, 0)]
        public void EachSideHasItsPictureTheRightWayRound(
            int side, int x, int y, int z, int rightX, int rightY, int rightZ, int topX, int topY, int topZ)
        {
            var ahead = new Vector3(x, y, z);
            var right = new Vector3(rightX, rightY, rightZ);
            var top = new Vector3(topX, topY, topZ);
            // A window in the top right quarter of the side, clockwise as seen from the eye.
            Vector3[] window = { ahead, ahead + top / 2, ahead + top / 2 + right / 2, ahead + right / 2 };
            SkyPiece piece = Look(NO_SIDES, STILL, window.Select(corner => corner * 64).ToArray()).Single();

            Assert.That(piece.Side, Is.EqualTo(side));
            AssertCorners(piece,
                (ahead, new Vector2(0.5f, 0.5f)), (ahead + top / 2, new Vector2(0.5f, 0.25f)),
                (ahead + top / 2 + right / 2, new Vector2(0.75f, 0.25f)), (ahead + right / 2, new Vector2(0.75f, 0.5f)));
        }

        [Test]
        public void AWindowAcrossAnEdgeOfTheBoxShowsOnBothSides()
        {
            // From straight ahead to far beyond the edge between the sides 0 and 1.
            IReadOnlyList<SkyPiece> pieces = Look(NO_SIDES, STILL, Wall(100, 0, 400, -50, 50));

            Assert.That(pieces.Select(piece => piece.Side), Is.EquivalentTo(new[] { 0, 1 }));
            AssertWays(pieces.Single(piece => piece.Side == 0),
                new Vector3(1, 0, 0.5f), new Vector3(1, 0, -0.5f), new Vector3(1, 1, -0.5f), new Vector3(1, 1, 0.5f));
            // Where it begins, at the edge, half as high as wide; at its end a quarter as far to the right.
            AssertWays(pieces.Single(piece => piece.Side == 1),
                new Vector3(1, 1, 0.5f), new Vector3(1, 1, -0.5f), new Vector3(0.25f, 1, -0.5f),
                new Vector3(0.25f, 1, 0.5f));
        }

        [Test]
        public void OnePieceHoldsAllWindowsOfASide()
        {
            SkyPiece piece = Look(NO_SIDES, STILL, Wall(100, -50, -25, 0, 10), Wall(200, 100, 200, -100, -50)).Single();

            AssertWays(piece,
                new Vector3(1, 1, 0.1f), new Vector3(1, -0.5f, 0.1f), new Vector3(1, -0.5f, -0.5f),
                new Vector3(1, 1, -0.5f));
        }

        [Test]
        public void ThePictureIsNotUsedUpToItsEdges()
        {
            // Wider than the whole side.
            Vector3[] window = Wall(10, -500, 500, -500, 500);

            foreach ((Sky sky, float inset) in new[] { (STILL, INSET), (TURNS, 2 * INSET) })
            {
                SkyCorner[] corners = Corners(Look(NO_SIDES, sky, window).Single(piece => piece.Side == 0));
                Assert.That(corners.Min(corner => corner.OnPicture.X), Is.EqualTo(inset).Within(1e-5f));
                Assert.That(corners.Max(corner => corner.OnPicture.X), Is.EqualTo(1 - inset).Within(1e-5f));
                Assert.That(corners.Min(corner => corner.OnPicture.Y), Is.EqualTo(inset).Within(1e-5f));
                Assert.That(corners.Max(corner => corner.OnPicture.Y), Is.EqualTo(1 - inset).Within(1e-5f));
                Assert.That(corners.Max(corner => corner.Way.Y), Is.EqualTo(REACH).Within(1f));
            }
        }

        [Test]
        public void ASkyThatTurnsIsDrawnWhole()
        {
            IReadOnlyList<SkyPiece> pieces = Look(NO_SIDES, TURNS, Wall(100, -10, 10, -10, 10));

            Assert.That(pieces.Select(piece => piece.Side), Is.EquivalentTo(new[] { 0, 1, 2, 3, 4, 5 }));
            Assert.That(pieces.SelectMany(Corners).All(
                corner => Vector3.Distance(Vector3.Abs(corner.Way), new Vector3(REACH)) < 1f), Is.True);
        }

        [Test]
        public void WithoutAWindowThereIsNoSky()
        {
            Assert.That(Look(NO_SIDES, STILL), Is.Empty);
            Assert.That(Look(NO_SIDES, TURNS), Is.Empty);
        }

        [Test]
        public void AWindowSeenFromBehindIsShut()
        {
            Vector3[] window = Wall(100, -50, 50, -50, 50);
            Array.Reverse(window);

            Assert.That(Look(NO_SIDES, STILL, window), Is.Empty);
            Assert.That(Look(NO_SIDES, TURNS, window), Is.Empty);
        }

        [Test]
        public void OnlyWindowsInTheViewCount()
        {
            // The leaves reach from 0 to 100 and from 100 to 200, each with a window. The view keeps what is right of X.
            Plane RightOf(float x) => new Plane(Vector3.UnitX, -x);
            Vector3[] near = Wall(90, -9, 9, -9, 9);
            Vector3[] far = Wall(200, -100, 100, -100, 100);

            Assert.That(WidthWithin(RightOf(50)), Is.EqualTo(0.5f).Within(0.001f));
            // The window at 90 is outside, but the leaf it belongs to is not.
            Assert.That(WidthWithin(RightOf(95), nearOnly: true), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(WidthWithin(RightOf(105), nearOnly: true), Is.Zero);
            Assert.That(WidthWithin(RightOf(105)), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(WidthWithin(RightOf(205)), Is.Zero);

            float WidthWithin(Plane side, bool nearOnly = false)
            {
                var first = new MadeUpSpace.Leaf(0, 1, 0) { Highest = new Vector3(100, 100, 100) };
                var second = new MadeUpSpace.Leaf(1, 1, nearOnly ? new int[0] : new[] { 1 })
                {
                    Lowest = new Vector3(100, -100, -100), Highest = new Vector3(200, 100, 100),
                };
                var space = new MadeUpSpace(new MadeUpSpace.Cut(Vector3.UnitX, 100, second, first))
                {
                    Sees = { [0] = new[] { 0, 1 } },
                };
                IReadOnlyList<SkyPiece> pieces = Look(space, new[] { side }, STILL, near, far);
                return pieces.Count == 0 ? 0 : Corners(pieces.Single()).Max(corner => corner.Way.Y) / REACH;
            }
        }

        [Test]
        public void WindowsThatAreNotInSightAreShut()
        {
            var space = new MadeUpSpace(new MadeUpSpace.Cut(
                Vector3.UnitX, 50, new MadeUpSpace.Leaf(1, 1, 0), new MadeUpSpace.Leaf(0, 1)));

            Assert.That(Look(space, NO_SIDES, STILL, Wall(100, -50, 50, -50, 50)), Is.Empty);
        }

        [Test]
        public void AWindowBehindAShutPassageIsShut()
        {
            var space = new MadeUpSpace(new MadeUpSpace.Cut(
                Vector3.UnitX, 50, new MadeUpSpace.Leaf(1, 2, 0), new MadeUpSpace.Leaf(0, 1)))
            {
                Sees = { [0] = new[] { 0, 1 } }, Passages = { (1, 2, 4) },
            };
            ISight sight = Read(space, new[] { Wall(100, -50, 50, -50, 50) }).Sight();

            sight.LookFrom(Vector3.Zero, new HashSet<int>());
            Assert.That(sight.SkyWithin(NO_SIDES, STILL), Is.Empty);
            sight.LookFrom(Vector3.Zero, new HashSet<int> { 4 });
            Assert.That(sight.SkyWithin(NO_SIDES, STILL), Has.Count.EqualTo(1));
        }

        [Test]
        public void WindowsAreNotDrawnThemselves()
        {
            IMap map = Read(null, new[] { Wall(100, -50, 50, -50, 50) });

            Assert.That(map.Faces, Is.Empty);
        }

        // ---- Helpers

        // A wall that looks to the eye, at an X.
        private static Vector3[] Wall(float x, float right, float left, float bottom, float top) => new[]
        {
            new Vector3(x, left, bottom), new Vector3(x, left, top), new Vector3(x, right, top),
            new Vector3(x, right, bottom),
        };

        private static IReadOnlyList<SkyPiece> Look(Plane[] sides, Sky sky, params Vector3[][] windows) => Look(
            new MadeUpSpace(new MadeUpSpace.Leaf(0, 1, Enumerable.Range(0, windows.Length).ToArray())), sides, sky, windows);

        private static IReadOnlyList<SkyPiece> Look(
            MadeUpSpace space, Plane[] sides, Sky sky, params Vector3[][] windows)
        {
            ISight sight = Read(space, windows).Sight();
            sight.LookFrom(Vector3.Zero, new HashSet<int>());
            return sight.SkyWithin(sides, sky);
        }

        private static IMap Read(MadeUpSpace space, Vector3[][] windows)
        {
            var made = new MadeUpMap { Space = space };
            int finish = made.AddFinish("plain", SKY);
            foreach (Vector3[] window in windows)
            {
                made.AddFace(finish, window);
            }

            return new MadeUpLevel().Read(made);
        }

        private static SkyCorner[] Corners(SkyPiece piece) =>
            new[] { piece.First, piece.Second, piece.Third, piece.Fourth };

        // The ways are given as if the box reached one unit.
        private static void AssertWays(SkyPiece piece, params Vector3[] ways)
        {
            SkyCorner[] corners = Corners(piece);
            foreach (Vector3 way in ways)
            {
                Assert.That(corners.Count(corner => Vector3.Distance(corner.Way, way * REACH) < 10f), Is.EqualTo(1),
                    $"a corner at {way}: {string.Join(" ", corners.Select(corner => corner.Way / REACH))}");
            }

            AssertClockwise(corners);
        }

        private static void AssertCorners(SkyPiece piece, params (Vector3 Way, Vector2 OnPicture)[] expected)
        {
            SkyCorner[] corners = Corners(piece);
            AssertWays(piece, expected.Select(corner => corner.Way).ToArray());
            foreach ((Vector3 way, Vector2 onPicture) in expected)
            {
                SkyCorner corner = corners.First(one => Vector3.Distance(one.Way, way * REACH) < 10f);
                Assert.That(Vector2.Distance(corner.OnPicture, onPicture), Is.LessThan(0.002f),
                    $"{corner.OnPicture}, expected {onPicture}");
            }
        }

        private static void AssertClockwise(SkyCorner[] corners)
        {
            Vector3 round = Vector3.Cross(corners[2].Way - corners[0].Way, corners[1].Way - corners[0].Way);
            Assert.That(Vector3.Dot(round, corners[0].Way), Is.LessThan(0f), "clockwise as seen from the eye");
        }
    }
}
