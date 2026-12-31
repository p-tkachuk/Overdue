using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Quaternion = System.Numerics.Quaternion;
using Plane = System.Numerics.Plane;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>The sky: spec.md, 9.</summary>
    public sealed class SkyDrawingTests
    {
        private const float REACH = 1000f;

        private static readonly Color32 RED = new Color32(255, 0, 0, 255);
        private static readonly Color32 GREEN = new Color32(0, 255, 0, 255);
        private static readonly Color32 BLUE = new Color32(0, 0, 255, 255);

        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Pictures.Add("ahead", MadeUpPictures.Quarters(16, RED, GREEN, BLUE, new Color32(200, 200, 200, 0)));
            level.Paint("other", 90, 80, 70);
            level.Paint("grey", 100, 100, 100);
            level.SetSky(0f, Vector3.Zero, "other", "ahead", "other", "other", "other", "other");
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ASideOfTheBoxShowsItsPicture()
        {
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.25), 255, 0, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.25), 0, 255, 0);
            DrawnLevel.AssertColor(level.At(0.25, 0.75), 0, 0, 255);
            DrawnLevel.AssertColor(level.At(0.75, 0.75), 200, 200, 200, 3, "Its alpha does not matter:");
        }

        [Test]
        public void OnlyItsPiecesAreDrawn()
        {
            // The upper left quarter from another side, and a strip on the right.
            level.Map.SkyPieces.Add(Ahead(0, 1, 0, 0.75f, 0));
            level.Map.SkyPieces.Add(Ahead(1, -0.5f, -1, 1, -1));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.25), 90, 80, 70);
            DrawnLevel.AssertColor(level.At(0.9, 0.25), 0, 255, 0);
            DrawnLevel.AssertColor(level.At(0.25, 0.75), 0, 0, 0);
            DrawnLevel.AssertColor(level.At(0.6, 0.25), 0, 0, 0);
        }

        [Test]
        public void ItGoesWithTheEye()
        {
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Shown.Eye = new Eye(new Vector3(500, -3000, 77), Vector3.Zero, 90);
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.25), 255, 0, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.25), 0, 255, 0);
        }

        [Test]
        public void ItsPicturesAreNotRepeatedAtTheirEdges()
        {
            // Four pixels, each a quarter of the view: at the very edges only the outer ones are seen.
            level.Pictures.Add("ahead", MadeUpPictures.Stripes(4, RED, GREEN, GREEN, BLUE));
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0, 60), 255, 0, 0);
            DrawnLevel.AssertColor(level.At(DrawnLevel.WIDTH - 1, 60), 0, 0, 255);
        }

        [Test]
        public void ItHasNoSmallerCopies()
        {
            // Fine stripes, seen at a quarter of their size: smaller copies would show one grey.
            level.Pictures.Add("ahead", MadeUpPictures.Of(640, 64,
                (across, down) => across % 6 < 3 ? (Color32)Color.white : (Color32)Color.black));
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw();
            Assert.That(level.Count(color => color.r < 40 || color.r > 215),
                Is.GreaterThan(DrawnLevel.WIDTH * DrawnLevel.HEIGHT / 3));
        }

        [TestCase(Cover.Solid)]
        [TestCase(Cover.CutOut)]
        public void ItIsAsFarAwayAsItsCorners(Cover coverOfTheBody)
        {
            int body = level.Map.AddBody(new Vector3(1200, 0, -900), new Vector3(1200, 1200, 900));
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(900, 900, 500, 700, 100));
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(1200, -600, -1200, 900, 100));
            level.Map.Add(
                DrawnLevel.Look("grey", coverOfTheBody), DrawnLevel.Wall(1200, 1200, 600, -100, -900), body: body);
            level.AddThing(body);
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.1, 0.25), 100, 100, 100, 3, "nearer than the sky");
            DrawnLevel.AssertColor(level.At(0.9, 0.25), 0, 255, 0, 3, "farther than the sky, of the world");
            DrawnLevel.AssertColor(level.At(0.1, 0.75), 100, 100, 100, 3, "farther than the sky, of another body");
        }

        [Test]
        public void SolidThingsOfOthersAreSeenBeforeItHoweverFarAway()
        {
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Prepare();
            using var person = new OthersPane(1500, new Color(0.2f, 0.4f, 0.6f, 1), OthersPane.SOLID);
            DrawnLevel.AssertColor(level.Draw().Middle, 51, 102, 153);
        }

        [Test]
        public void ItIsSeenThroughGlassAndHasNoFog()
        {
            level.Paint("glass", 0, 0, 0, 128);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(50, 50, 0));
            level.Map.SkyPieces.Add(Ahead(0, 1, -1, 1, -1));
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitY);
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 90, 80, 70);
            Assert.That((int)level.At(0.25, 0.5).r, Is.EqualTo(45).Within(3));
        }

        [Test]
        public void ItTurnsAboutItsAxis()
        {
            // 400 degrees a second, for 0.075 seconds: what was ahead is 30 degrees to the left. These seconds go on in
            // every frame, so how far the time is from tick to tick does not count.
            level.SetSky(400f, new Vector3(0, 0, 2), "other", "ahead", "other", "other", "other", "other");
            level.Level.Weather.SkySeconds = 0.075;
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw(0.5f);

            // The middle of the side, where red and green meet, a bit above the middle of the picture.
            int border = (int)((1 - Math.Tan(Math.PI / 6)) / 2 * DrawnLevel.WIDTH);
            DrawnLevel.AssertColor(level.At(border - 12, 45), 255, 0, 0);
            DrawnLevel.AssertColor(level.At(border + 12, 45), 0, 255, 0);
        }

        [Test]
        public void WithoutPicturesItIsBlack()
        {
            level.SetSky(0f, Vector3.Zero);
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(1500, 1500, 0, 1200, -1200));
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw();
            Assert.That(level.Count(color => color.r > 0), Is.Zero, "It hides what is farther away.");
        }

        [Test]
        public void AnotherSkyShowsAtOnce()
        {
            level.Map.SkyPieces.Add(Ahead(1, 1, -1, 1, -1));
            level.Draw();
            level.Paint("night", 10, 20, 60);
            level.SetSky(0f, Vector3.Zero, "night", "night", "night", "night", "night", "missing too");
            DrawnLevel.AssertColor(level.Draw().Middle, 10, 20, 60);
            level.Map.SkyPieces.Clear();
            Assert.That(level.Draw().Count(color => color.b > 0), Is.Zero);
        }

        [TestCase(160, 120, 0f)]
        [TestCase(160, 120, 30f)]
        [TestCase(192, 108, 0f)]
        public void TheSidesOfTheViewAreThoseOfThePicture(int width, int height, float roll)
        {
            using var picture = new DrawnLevel(width, height);
            picture.Shown.Eye = new Eye(new Vector3(10, 20, 30), new Vector3(-20, 40, roll), 90);
            picture.Draw();
            Plane[] sides = picture.Map.SkySides;
            Assert.That(sides, Has.Length.EqualTo(4));
            float half = 0.75f * width / height;

            // Just inside and just outside of the picture's edges, at different distances.
            foreach (float distance in new[] { 1f, 5000f })
            {
                foreach ((float left, float up) in new[]
                {
                    (half, 0f), (-half, 0f), (0f, 0.75f), (0f, -0.75f), (half * 0.9f, 0.7f),
                })
                {
                    string where = $"{left} {up}";
                    Assert.That(Lowest(sides, roll, distance, left * 0.99f, up * 0.99f), Is.GreaterThan(0f), where);
                    if (left == 0f || up == 0f)
                    {
                        Assert.That(Lowest(sides, roll, distance, left * 1.01f, up * 1.01f), Is.LessThan(0f), where);
                    }
                }
            }
        }

        // How far a place in the view is before the side that it is the least before.
        private static float Lowest(Plane[] sides, float roll, float distance, float left, float up)
        {
            Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 40 * MathF.PI / 180)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -20 * MathF.PI / 180)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll * MathF.PI / 180);
            Vector3 place = new Vector3(10, 20, 30) + Vector3.Transform(new Vector3(1, left, up) * distance, turn);
            return sides.Min(side => Plane.DotCoordinate(side, place));
        }

        // A piece of the side that lies ahead, whose picture is as wide as the view: from 1 on the left to -1 on the
        // right, and from 1 at the top to -1 at the bottom.
        private static SkyPiece Ahead(int side, float left, float right, float top, float bottom)
        {
            SkyCorner Corner(float y, float z) => new SkyCorner(
                new Vector3(REACH, y * REACH, z * REACH), new Vector2((1 - y) / 2, (1 - z) / 2));
            return new SkyPiece(
                side, Corner(left, top), Corner(right, top), Corner(right, bottom), Corner(left, bottom));
        }
    }
}
