using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Where the picture is taken from, and the gamma over it: spec.md, 2 and 11.</summary>
    public sealed class CameraTests
    {
        // A dot 100 units away in the direction that the angles name has to be in the middle of the picture.
        [TestCase(0, 0, 100, 0, 0)]
        [TestCase(0, 90, 0, 100, 0)]
        [TestCase(0, -30, 86.6f, -50, 0)]
        [TestCase(30, 0, 86.6f, 0, -50)]
        [TestCase(-30, 90, 0, 86.6f, 50)]
        public void ItLooksWhereTheAnglesSay(float pitch, float yaw, float x, float y, float z)
        {
            using var level = new DrawnLevel();
            var eye = new Vector3(300, -200, 50);
            AddCube(level, eye + new Vector3(x, y, z), 5);
            level.Shown.Eye = new Eye(eye, new Vector3(pitch, yaw, 0), 90);
            level.Draw();
            Assert.That(level.Middle.r, Is.EqualTo(255));
            Assert.That(level.Count(color => color.r > 0), Is.InRange(40, 200));
        }

        [Test]
        public void APositiveRollPutsItsLeftSideUp()
        {
            using var level = new DrawnLevel();

            // Above the eye's way. The left side goes up, so what was above comes to the right... of a turned head.
            AddCube(level, new Vector3(100, 0, 50), 5);
            level.Shown.Eye = new Eye(Vector3.Zero, new Vector3(0, 0, 90), 90);
            level.Draw();
            Assert.That(level.At(0.25, 0.5).r, Is.EqualTo(255));
        }

        [TestCase(160, 120, 90, 0.995, 1.0)]
        [TestCase(160, 120, 60, 0.995, 1.0)]
        [TestCase(192, 108, 90, 0.75, 1.0)]
        [TestCase(120, 160, 90, 0.995, 0.5625)]
        public void TheAngleIsThatOfAPictureOfFourByThree(
            int width, int height, float angle, double partAcross, double partDown)
        {
            using var level = new DrawnLevel(width, height);
            float half = 100 * MathF.Tan(angle * MathF.PI / 360);
            level.Map.Add(DrawnLevel.Look(level.Paint("red", 255, 0, 0)),
                DrawnLevel.Wall(100, half, -half, half * 0.75f, -half * 0.75f));
            level.Shown.Eye = new Eye(Vector3.Zero, Vector3.Zero, angle);
            level.Draw();
            int across = Enumerable.Range(0, width).Count(column => level.At(column, height / 2).r > 128);
            int down = Enumerable.Range(0, height).Count(row => level.At(width / 2, row).r > 128);
            Assert.That(across / (double)width, Is.EqualTo(partAcross).Within(0.012));
            Assert.That(down / (double)height, Is.EqualTo(partDown).Within(0.012));
        }

        [Test]
        public void ItDrawsFromTwoUnitsOnToTheFarEndOfTheMap()
        {
            using var level = new DrawnLevel();
            level.Map.Add(DrawnLevel.Look(level.Paint("red", 255, 0, 0)), DrawnLevel.Wall(2.5f, 2.5f, 0, 2, -2));
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(14000, 0, -14000, 11000, -11000));
            level.Draw();
            Assert.That(level.At(0.25, 0.5).r, Is.EqualTo(255));
            Assert.That(level.At(0.75, 0.5).r, Is.EqualTo(255));
        }

        [TestCase(1f)]
        [TestCase(1.4f)]
        [TestCase(0.5f)]
        public void TheGammaChangesTheFinishedPicture(float gamma) => CheckGamma(gamma, 1);

        private static void CheckGamma(float gamma, int samples)
        {
            using var level = new DrawnLevel(samples: samples);
            level.Paint("dark", 60, 0, 255);
            level.Paint("glass", 0, 200, 0, 128);
            level.Map.Add(DrawnLevel.Look("dark"), DrawnLevel.Wall(100));
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(50, 50, 0));
            level.Shown.Gamma = gamma;
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.75, 0.5), Raised(60, gamma), 0, 255);
            DrawnLevel.AssertColor(level.At(0.25, 0.5), Raised(30, gamma), Raised(100, gamma), Raised(127, gamma));
        }

        [Test]
        public void AnotherGammaShowsAtOnce()
        {
            using var level = new DrawnLevel();
            level.Map.Add(DrawnLevel.Look(level.Paint("dark", 60, 0, 255)), DrawnLevel.Wall(100));
            foreach (float gamma in new[] { 1f, 1.4f, 2f, 1f })
            {
                level.Shown.Gamma = gamma;
                DrawnLevel.AssertColor(level.Draw().Middle, Raised(60, gamma), 0, 255, 3, $"{gamma}:");
            }
        }

        [Test]
        public void ThePictureOfAnotherCameraKeepsItsColours()
        {
            using var level = new DrawnLevel();
            level.Map.Add(DrawnLevel.Look(level.Paint("dark", 60, 0, 255)), DrawnLevel.Wall(100));
            level.Shown.Gamma = 1.4f;
            DrawnLevel.AssertColor(level.Draw().Middle, Raised(60, 1.4f), 0, 255);
            DrawnLevel.AssertColor(level.RenderWithAnother().Middle, 60, 0, 255);
            DrawnLevel.AssertColor(level.Draw().Middle, Raised(60, 1.4f), 0, 255);
        }

        [TestCase(4, 1f)]
        [TestCase(1, 2f)]
        [TestCase(4, 2f)]
        public void ItWorksWithFinerPictures(int samples, float scale) =>
            WithPipeline(samples, scale, () => CheckGamma(1.4f, samples));

        // How many pixels along the edges of a slanted pane are of a colour between.
        [TestCase(1, 1f, 0, 0)]
        [TestCase(4, 1f, 80, 400)]
        [TestCase(4, 2f, 160, 400)]
        public void FourSamplesMakeTheEdgesSmooth(int samples, float scale, int least, int most) =>
            WithPipeline(samples, scale, () =>
            {
                using var level = new DrawnLevel(samples: samples);
                level.Map.Add(DrawnLevel.Look(level.Paint("white", 255, 255, 255)), new[]
                {
                    new Vector3(100, 50, 60), new Vector3(100, -30, 60),
                    new Vector3(100, -50, -60), new Vector3(100, 30, -60),
                });
                level.Draw();
                Assert.That(level.Count(color => color.r > 10 && color.r < 245), Is.InRange(least, most));
            });

        private static void WithPipeline(int samples, float scale, Action test)
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            int samplesBefore = pipeline.msaaSampleCount;
            float scaleBefore = pipeline.renderScale;
            try
            {
                pipeline.msaaSampleCount = samples;
                pipeline.renderScale = scale;
                test();
            }
            finally
            {
                pipeline.msaaSampleCount = samplesBefore;
                pipeline.renderScale = scaleBefore;
            }
        }

        private static double Raised(double value, float gamma) => Math.Pow(value / 255, 1 / gamma) * 255;

        // Seen from all sides.
        private static void AddCube(DrawnLevel level, Vector3 middle, float half)
        {
            level.Paint("red", 255, 0, 0);
            foreach (Vector3 front in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }
                .SelectMany(axis => new[] { axis, -axis }))
            {
                Vector3 up = front.Z == 0 ? Vector3.UnitZ : Vector3.UnitX;
                Vector3 right = Vector3.Cross(up, front);
                level.Map.Add(DrawnLevel.Look("red"), new[] { (-1, 1), (1, 1), (1, -1), (-1, -1) }
                    .Select(corner => middle + (front + right * corner.Item1 + up * corner.Item2) * half).ToArray());
            }
        }
    }
}
