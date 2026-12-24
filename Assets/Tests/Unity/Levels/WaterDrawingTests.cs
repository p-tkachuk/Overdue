using System;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Water: spec.md, 5.</summary>
    public sealed class WaterDrawingTests
    {
        private static readonly Color32 WHITE = new Color32(255, 255, 255, 255);

        private DrawnLevel level;

        [SetUp]
        public void Begin() => level = new DrawnLevel();

        [TearDown]
        public void End() => level.Dispose();

        private static Surface Water(string picture, float wave = 0f, bool isShaded = false, float drift = 0f) =>
            new Surface(new[] { picture }, 0f, Cover.Solid, 0.5f, 1f, drift, true, wave, isShaded);

        private static double Height(double seconds, double x, double y) =>
            4 * Math.Sin(1.5 * seconds + 0.01 * x) + 4 * Math.Sin(3 * seconds + 0.07 * y) + 4 * Math.Sin(x * y / 2);

        [TestCase(0)]
        [TestCase(7)]
        [TestCase(31)]
        [TestCase(360000)]
        public void ThePictureRipples(int ticks)
        {
            // One picture is 64 units, whatever its size; a corner lies on each 8 units, so that nearly nothing is lost
            // between them. The stripe is where the picture is white.
            level.Pictures.Add("stripe", MadeUpPictures.Of(128, 128,
                (across, down) => across >= 32 && across < 64 ? WHITE : (Color32)Color.black));
            for (int column = 0; column < 25; column++)
            {
                AddPiece(Water("stripe"), column * 8);
            }

            level.Level.Ticks = ticks;
            level.Draw();
            double seconds = ticks * 0.1;
            int differences = 0;
            for (int pixel = 0; pixel < DrawnLevel.WIDTH; pixel++)
            {
                double across = (pixel + 0.5) / DrawnLevel.WIDTH * 200;
                double shown = across + 4 * Math.Sin(across / 8 + seconds / 4);
                double part = shown / 64 - Math.Floor(shown / 64);
                bool isWhite = part >= 0.25 && part < 0.5;
                bool isAtRim = Math.Abs(part - 0.25) < 0.03 || Math.Abs(part - 0.5) < 0.03;
                differences += !isAtRim && level.At(pixel, 60).r > 64 != isWhite ? 1 : 0;
            }

            Assert.That(differences, Is.Zero);
        }

        [Test]
        public void WaterDriftsToTheRightAndDown()
        {
            level.Pictures.Add("quarters", MadeUpPictures.Quarters(
                64, new Color32(255, 0, 0, 255), new Color32(0, 255, 0, 255), new Color32(0, 0, 255, 255), WHITE));

            // Small, so that the ripple hardly counts: at first (12, 12) shows about itself.
            level.Map.Add(Water("quarters", drift: 0.5f), DrawnLevel.Wall(100, 100, 68, 75, 43));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.06, 0.08), 127, 0, 0);

            // After half a second it has moved by a quarter of the picture to the right and down: (6, 6) shows about
            // (-10, -10), which is the lower right quarter of the picture beside. After one and a half it is three
            // quarters, and (6, 6) shows (-42, -42), which is the upper left one.
            level.Level.Ticks = 5;
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.03, 0.04), 127, 127, 127, 3, "after half a second");
            level.Level.Ticks = 15;
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.03, 0.04), 127, 0, 0, 3, "after one and a half");
        }

        [TestCase(0, 1f)]
        [TestCase(13, 1f)]
        [TestCase(13, 0.5f)]
        [TestCase(360007, 0.25f)]
        public void WavesLiftTheWholeWallAndNotAlongItsFront(int ticks, float wave)
        {
            // A small wall far from the middle of the map, whose corners rise and fall each by their own place.
            level.Map.Add(Water(level.Paint("white", 255, 255, 255), wave), new[]
            {
                new Vector3(50, 40, 0), new Vector3(50, -40, 0), new Vector3(50, -40, -30), new Vector3(50, 40, -30),
            });
            level.Level.Ticks = ticks;
            level.Draw();
            foreach (double part in new[] { 0.05, 0.5, 0.95 })
            {
                double left = Height(ticks * 0.1, 50, 40) * wave;
                double right = Height(ticks * 0.1, 50, -40) * wave;
                double top = left + (right - left) * part;
                int column = (int)((10 + 80 * part) / 100 * DrawnLevel.WIDTH);
                double row = (0.5 - top / 75) * DrawnLevel.HEIGHT;
                Assert.That(level.FirstRow(column, color => color.r > 60), Is.EqualTo(row).Within(1.6), $"at {part}");
            }
        }

        [TestCase(0, 0f)]
        [TestCase(11, 0f)]
        [TestCase(11, 0.02f)]
        public void WavesShade(int ticks, float swell)
        {
            level.Map.Add(Water(level.Paint("white", 255, 255, 255), 0.01f, true), DrawnLevel.Wall(50, 60, 40));
            level.Shown.WaterSwell = swell;
            level.Level.Ticks = ticks;
            level.Draw();

            // At the left rim, near its lower corner, and at the right rim, near the upper one.
            double left = 0.5 + 0.01 * Height(ticks * 0.1, 50, 60);
            double right = 0.5 + 0.01 * Height(ticks * 0.1, 50, 40);
            for (int column = 0; column < 16; column++)
            {
                double y = 50 - (column + 0.5) / DrawnLevel.WIDTH * 100;
                double expected = left + (right - left) * (60 - y) / 20;
                DrawnLevel.AssertColor(level.At(column, 60), expected * 255, expected * 255, expected * 255);
            }
        }

        [Test]
        public void AQuakeLiftsTheWater()
        {
            const float WAVE = 0.5f;
            const float SWELL = 1.5f;
            level.Map.Add(Water(level.Paint("white", 255, 255, 255), WAVE), new[]
            {
                new Vector3(100, 20, 0), new Vector3(100, -20, 0),
                new Vector3(100, -20, -60), new Vector3(100, 20, -60),
            });
            level.Map.Add(Water("white"), new[]
            {
                new Vector3(100, 80, 0), new Vector3(100, 40, 0), new Vector3(100, 40, -60), new Vector3(100, 80, -60),
            });
            level.Shown.WaterSwell = SWELL;
            level.Level.Ticks = 4;
            level.Draw();
            double left = Height(0.4, 100, 20) * (WAVE + SWELL) + 2 * SWELL / WAVE;
            double right = Height(0.4, 100, -20) * (WAVE + SWELL) + 2 * SWELL / WAVE;
            double row = (0.5 - (left + right) / 2 / 150) * DrawnLevel.HEIGHT;
            Assert.That(level.FirstRow(80, color => color.r > 60), Is.EqualTo(row).Within(1.6));
            Assert.That(level.FirstRow(32, color => color.r > 60), Is.EqualTo(60).Within(1), "Still water stays.");
        }

        [TestCase(1f, 0f, -80f)]
        [TestCase(0.5f, 1.5f, -95f)]
        public void WaterThatOnlyItsWavesBringIntoTheViewIsSeen(float wave, float swell, float top)
        {
            // The view ends at -75 there. At this time the waves lift both corners by 10 units, times the wave.
            const int TICKS = 41;
            const float LEFT = 19;
            const float RIGHT = -54;
            Assert.That(Height(TICKS * 0.1, 100, LEFT), Is.GreaterThan(10));
            Assert.That(Height(TICKS * 0.1, 100, RIGHT), Is.GreaterThan(10));
            level.Map.Add(Water(level.Paint("white", 255, 255, 255), wave), new[]
            {
                new Vector3(100, LEFT, top), new Vector3(100, RIGHT, top),
                new Vector3(100, RIGHT, -200), new Vector3(100, LEFT, -200),
            });
            level.Shown.WaterSwell = swell;
            level.Level.Ticks = TICKS;
            level.Draw();
            Assert.That((int)level.At(90, DrawnLevel.HEIGHT - 2).r, Is.EqualTo(127).Within(3));
        }

        [Test]
        public void WaterOnADoorWavesAsItDidWhereTheMapHasIt()
        {
            int body = level.Map.AddBody(new Vector3(50, -40, -30), new Vector3(50, 40, 0));
            level.Map.Add(Water(level.Paint("white", 255, 255, 255), 1f), new[]
            {
                new Vector3(50, 40, 0), new Vector3(50, -40, 0), new Vector3(50, -40, -30), new Vector3(50, 40, -30),
            }, body: body);
            level.AddThing(body).PutAt(new Vector3(10, 7, 3), Vector3.Zero);
            level.Level.Ticks = 13;
            level.Shown.Eye = new Eye(new Vector3(10, 7, 3), Vector3.Zero, 90);
            level.Draw();
            double middle = (Height(1.3, 50, 40) + Height(1.3, 50, -40)) / 2;
            Assert.That(level.FirstRow(80, color => color.r > 60),
                Is.EqualTo((0.5 - middle / 75) * DrawnLevel.HEIGHT).Within(1.6));
        }

        // Eight units wide, with its picture counted from the left end of the view.
        private void AddPiece(Surface look, float left)
        {
            Vector3[] corners = DrawnLevel.Wall(100, 100 - left, 92 - left, 4, -4);
            level.Map.Add(look, corners, shift: left);
        }
    }
}
