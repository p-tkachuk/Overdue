using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>The corners and triangles of faces, and how water is cut into pieces.</summary>
    public sealed class ShapeTests
    {
        private const uint WATER = 0x8;

        private static readonly Vector3[] SLOPE =
        {
            new Vector3(0, 0, 0), new Vector3(0, 48, 0), new Vector3(24, 60, 24), new Vector3(48, 48, 48),
            new Vector3(48, 0, 48),
        };

        [Test]
        public void AFaceHasTheCornersOfItsOutlineAndTheirMiddle()
        {
            Face face = Read(SLOPE);

            Assert.That(face.Corners.Select(corner => corner.Place), Is.EquivalentTo(SLOPE));
            AssertNear(face.Middle, new Vector3(24, 31.2f, 24));
        }

        [Test]
        public void ItsTrianglesCoverItOnceAndLookToItsFront()
        {
            Face face = Read(SLOPE);

            // Up and to the left.
            AssertCovers(face, Vector3.Normalize(new Vector3(-1, 0, 1)), 48 * 48 * MathF.Sqrt(2) + 24 * 12 * MathF.Sqrt(2));
        }

        [Test]
        public void ACeilingLooksDown() =>
            AssertCovers(Read(MadeUpMap.Ceiling(0, 0, 64, 32, 100)), -Vector3.UnitZ, 64 * 32);

        [Test]
        public void ACornersPlaceOnThePictureIsInPixels()
        {
            var map = new MadeUpMap();
            int finish = map.AddFinish("plain", 0, new Vector4(0.5f, 0, 0, 24), new Vector4(0, -2, 0.25f, 8));
            map.AddFace(finish, MadeUpMap.Floor(0, 16, 64, 80, 40));
            Face face = new MadeUpLevel().Read(map).Faces.Single();

            Assert.That(At(face, 0, 16, 40).OnPicture, Is.EqualTo(new Vector2(24, -14)));
            Assert.That(At(face, 64, 80, 40).OnPicture, Is.EqualTo(new Vector2(56, -142)));
        }

        [Test]
        public void WaterBeginsItsPictureAtTheMiddleOfTheMap()
        {
            var map = new MadeUpMap();
            int finish = map.AddFinish("plain", WATER, new Vector4(0.5f, 0, 0, 24), new Vector4(0, -2, 0.25f, 8));
            map.AddFace(finish, MadeUpMap.Floor(0, 16, 64, 80, 40));
            Face face = new MadeUpLevel().Read(map).Faces.Single();

            Assert.That(At(face, 0, 16, 40).OnPicture, Is.EqualTo(new Vector2(0, -22)));
            Assert.That(At(face, 64, 64, 40).OnPicture, Is.EqualTo(new Vector2(32, -118)));
        }

        // ---- Pieces of water

        [Test]
        public void WaterIsCutEvery64UnitsButLeavesNoNarrowStrip()
        {
            // 8 units are left behind the last cut, and 7 would be before the first one.
            Assert.That(CutsAcross(MadeUpMap.Floor(57, 0, 200, 64)), Is.EqualTo(new[] { 57f, 128f, 192f, 200f }));
            Assert.That(CutsAcross(MadeUpMap.Floor(56, 0, 199, 64)), Is.EqualTo(new[] { 56f, 64f, 128f, 199f }));
            Assert.That(CutsAcross(MadeUpMap.Floor(-70, 0, 70, 64)), Is.EqualTo(new[] { -70f, 0f, 70f }));
        }

        [Test]
        public void EachPieceHasItsTrianglesFromItsMiddle()
        {
            Face face = Read(MadeUpMap.Floor(0, 0, 128, 128), WATER);

            AssertPieces(face, new Vector3(32, 32, 0), new Vector3(96, 32, 0), new Vector3(32, 96, 0), new Vector3(96, 96, 0));
            Assert.That(face.Triangles.Count, Is.EqualTo(4 * 4 * 3));
            AssertCovers(face, Vector3.UnitZ, 128 * 128);
        }

        [Test]
        public void TheMiddleOfAPieceIsTheAverageOfItsCorners()
        {
            var triangle = new[] { new Vector3(0, 0, 0), new Vector3(0, 60, 0), new Vector3(30, 0, 0) };

            AssertPieces(Read(triangle, WATER), new Vector3(10, 20, 0));
        }

        [Test]
        public void AFallOfWaterIsCutAcrossItsHeightToo()
        {
            var wall = new[]
            {
                new Vector3(0, 0, 0), new Vector3(0, 0, 200), new Vector3(0, 100, 200), new Vector3(0, 100, 0),
            };
            Face face = Read(wall, WATER);

            Assert.That(Sorted(face, place => place.Y == 0, place => place.Z), Is.EqualTo(new[] { 0f, 64f, 128f, 192f, 200f }));
            Assert.That(Sorted(face, place => place.Z == 0, place => place.Y), Is.EqualTo(new[] { 0f, 64f, 100f }));
            AssertCovers(face, Vector3.UnitX, 100 * 200);
        }

        [Test]
        public void APieceIsMeasuredByItselfWhenItIsCutAcrossTheNextAxis()
        {
            // The left piece goes to 70 across Y, so that a cut at 64 would leave 6 units. The right one goes to 100.
            var outline = new[]
            {
                new Vector3(0, 0, 0), new Vector3(0, 64, 0), new Vector3(64, 70, 0), new Vector3(128, 100, 0),
                new Vector3(128, 0, 0),
            };
            Face face = Read(outline, WATER);

            AssertPieces(face, new Vector3(32, 33.5f, 0), new Vector3(96, 32, 0), new Vector3(96, 74.5f, 0));
            AssertCovers(face, Vector3.UnitZ, 64 * 67 + 64 * 85);
        }

        [Test]
        public void ItsMiddleIsThatOfTheWholeOutline() =>
            AssertNear(Read(SLOPE, WATER).Middle, new Vector3(24, 31.2f, 24));

        [Test]
        public void WhatIsNoWaterIsNotCut() =>
            Assert.That(Read(MadeUpMap.Floor(0, 0, 600, 600)).Corners.Count, Is.EqualTo(4));

        // Seen from above, each as the corners' places across and along: an L, a U, one that turns inwards only a little, a
        // line out and back, a line into the face and back, corners on straight sides, two squares that touch each
        // other at a corner, and a narrow strip.
        [TestCase(3072f, 0, 0, 0, 64, 32, 64, 32, 32, 64, 32, 64, 0)]
        [TestCase(2560f, 0, 0, 0, 64, 16, 64, 16, 16, 48, 16, 48, 64, 64, 64, 64, 0)]
        [TestCase(4000f, 0, 0, 0, 64, 32, 61, 64, 64, 64, 0)]
        [TestCase(4096f, 0, 0, 0, 64, 64, 64, 64, 32, 90, 32, 64, 32, 64, 0)]
        [TestCase(4096f, 0, 0, 0, 64, 64, 64, 64, 32, 30, 32, 64, 32, 64, 0)]
        [TestCase(4096f, 0, 0, 0, 20, 0, 40, 0, 64, 64, 64, 64, 30, 64, 0, 30, 0)]
        [TestCase(2048f, 0, 0, 0, 32, 32, 32, 32, 64, 64, 64, 64, 32, 32, 32, 32, 0)]
        [TestCase(512f, 0, 0, 0, 1, 100, 1, 400, 1, 512, 1, 512, 0, 450, 0, 200, 0)]
        public void AnyOutlineIsCoveredOnce(float size, params int[] places)
        {
            Vector3[] outline = Enumerable.Range(0, places.Length / 2)
                .Select(corner => new Vector3(places[corner * 2], places[corner * 2 + 1], 0)).ToArray();
            for (int first = 0; first < outline.Length; first++)
            {
                Vector3[] turned = outline.Skip(first).Concat(outline.Take(first)).ToArray();

                AssertCovers(Read(turned), Vector3.UnitZ, size);
            }
        }

        // The plane that the file gives such a face may be at any angle to it: here it stands upright.
        [Test]
        public void AFaceIsCoveredAlsoWhenItsPlaneDoesNotFitIt()
        {
            var map = new MadeUpMap();
            map.Fronts[map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 64, 64))] = Vector3.UnitX;

            AssertCovers(new MadeUpLevel().Read(map).Faces.Single(), Vector3.UnitZ, 4096);
        }

        // ---- Helpers

        private static Face Read(Vector3[] outline, uint flags = 0)
        {
            var map = new MadeUpMap();
            map.AddFace(map.AddFinish("plain", flags), outline);
            return new MadeUpLevel().Read(map).Faces.Single();
        }

        private static Corner At(Face face, float x, float y, float z) =>
            face.Corners.First(corner => corner.Place == new Vector3(x, y, z));

        private static float[] CutsAcross(Vector3[] outline) =>
            Sorted(Read(outline, WATER), place => place.Y == 0, place => place.X);

        private static float[] Sorted(Face face, Func<Vector3, bool> isTaken, Func<Vector3, float> along) => face.Corners
            .Select(corner => corner.Place).Where(isTaken).Select(along).Distinct().OrderBy(value => value).ToArray();

        // Each triangle has the middle of one piece as a corner, and only that.
        private static void AssertPieces(Face face, params Vector3[] middles)
        {
            var used = new HashSet<Vector3>();
            for (int at = 0; at < face.Triangles.Count; at += 3)
            {
                Vector3[] found = middles.Where(middle => Enumerable.Range(at, 3).Any(
                    corner => Vector3.Distance(face.Corners[face.Triangles[corner]].Place, middle) < 0.001f)).ToArray();
                Assert.That(found.Length, Is.EqualTo(1));
                used.Add(found[0]);
            }

            Assert.That(used.Count, Is.EqualTo(middles.Length));
        }

        private static void AssertCovers(Face face, Vector3 front, float size)
        {
            float sum = 0;
            for (int at = 0; at < face.Triangles.Count; at += 3)
            {
                Vector3 a = face.Corners[face.Triangles[at]].Place;
                Vector3 b = face.Corners[face.Triangles[at + 1]].Place;
                Vector3 c = face.Corners[face.Triangles[at + 2]].Place;
                Vector3 across = Vector3.Cross(c - a, b - a);
                float twice = Vector3.Dot(across, front);
                Assert.That(twice, Is.GreaterThanOrEqualTo(-0.01f), "A triangle looks to the back.");
                Assert.That((across - front * twice).Length(), Is.LessThan(0.1f), "A triangle leaves the plane.");
                sum += twice / 2;
            }

            Assert.That(sum, Is.EqualTo(size).Within(size * 0.0001f));
        }

        private static void AssertNear(Vector3 value, Vector3 expected) =>
            Assert.That(Vector3.Distance(value, expected), Is.LessThan(0.001f), $"{value}, expected {expected}");
    }
}
