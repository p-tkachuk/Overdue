using System;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>What lies over what, the veil, the gamma, and who sees it: spec.md, 4.</summary>
    public sealed class InterfaceOrderTests
    {
        private DrawnScreen screen;

        [SetUp]
        public void Begin() => screen = new DrawnScreen(400, 240);

        [TearDown]
        public void End() => screen.Dispose();

        [Test]
        public void EachLiesOverThoseBeforeIt()
        {
            Picture red = MadeUpPictures.Plain(new Color32(255, 0, 0, 255));
            Picture blue = MadeUpPictures.Plain(new Color32(0, 0, 255, 255));
            screen.Add(red, 0, 0, 400, 100);
            screen.Add(100, 0, 400, 100, DrawnScreen.GREEN);
            screen.Add(blue, 200, 0, 400, 100);
            screen.Add(red, 300, 0, 400, 100);
            screen.Draw();
            screen.AssertAt(40 + 25, 25, 'r');
            screen.AssertAt(40 + 75, 25, 'g');
            screen.AssertAt(40 + 125, 25, 'b');
            screen.AssertAt(40 + 175, 25, 'r');
        }

        [Test]
        public void ItLiesOverTheLevelHoweverNearThatIs()
        {
            AddWall(3);
            AddGlass(2.5f);
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            screen.AssertAt(200, 120, 'r');
            Assert.That((int)screen.At(10, 120).b, Is.GreaterThan(100));
        }

        [Test]
        public void ItIsMixedWithTheLevel()
        {
            AddWall(100);
            screen.Add(0, 0, 640, 480, new Vector4(1, 0, 0, 0.5f));
            screen.Draw();
            screen.AssertAt(200, 120, 127.5, 0, 127.5);
        }

        // ---- The veil

        [Test]
        public void TheVeilLiesOverAllOfTheLevelAndUnderTheCutouts()
        {
            AddWall(100);
            screen.Shown.Veil = new Vector4(1, 1, 0, 0.25f);
            screen.Add(0, 0, 640, 240, DrawnScreen.RED);
            screen.Draw();
            screen.AssertAt(200, 60, 'r');
            foreach ((int across, int down) in new[] { (200, 180), (5, 5), (395, 235) })
            {
                screen.AssertAt(across, down, 0.25 * 255, 0.25 * 255, 0.75 * 255);
            }
        }

        [Test]
        public void AVeilCanBeAdded()
        {
            AddWall(100, 100);
            screen.Shown.Veil = new Vector4(1, 0, 1, 0.5f);
            screen.Shown.IsVeilAdded = true;
            screen.Draw();
            screen.AssertAt(200, 120, 127.5, 0, 227.5);
            screen.Shown.IsVeilAdded = false;
            screen.Draw();
            screen.AssertAt(200, 120, 127.5, 0, 177.5);
        }

        [Test]
        public void TheVeilIsLimitedAndGoesAway()
        {
            AddWall(100);
            screen.Shown.Veil = new Vector4(2, -1, -1, 3);
            screen.Draw();
            screen.AssertAt(200, 120, 'r');
            screen.Shown.Veil = new Vector4(2, -1, -1, 0.5f);
            screen.Draw();
            screen.AssertAt(200, 120, 127.5, 0, 127.5);
            screen.Shown.Veil = new Vector4(1, 0, 0, 0);
            screen.Draw();
            screen.AssertAt(200, 120, 'b');
        }

        // ---- The gamma

        [Test]
        public void TheGammaCountsForAll()
        {
            AddWall(100, 100);
            screen.Shown.Veil = new Vector4(1, 0, 0, 0.25f);
            screen.Add(0, 0, 320, 480, new Vector4(0, 0.5f, 0, 0.5f));
            screen.Shown.Gamma = 2;
            screen.Draw();
            screen.AssertAt(300, 120, Raised(63.75, 2), 0, Raised(75, 2), 4);
            screen.AssertAt(100, 120, Raised(31.875, 2), Raised(63.75, 2), Raised(37.5, 2), 4);
            screen.Shown.Gamma = 1;
            screen.Draw();
            screen.AssertAt(100, 120, 31.875, 63.75, 37.5);
        }

        [Test]
        public void TheGammaCountsForThePicturesToo()
        {
            screen.Add(MadeUpPictures.Plain(new Color32(64, 128, 0, 255)), 0, 0, 640, 480);
            screen.Shown.Gamma = 1.4f;
            screen.Draw();
            screen.AssertAt(200, 120, Raised(64, 1.4f), Raised(128, 1.4f), 0);
        }

        [Test]
        public void TheGammaCountsBeforeThereIsALevel()
        {
            screen.Shown.Gamma = 2;
            screen.Shown.Veil = new Vector4(1, 0, 0, 0.25f);
            screen.Add(0, 0, 320, 480, new Vector4(0, 0.5f, 0, 1));
            screen.DrawWithoutLevel();
            screen.AssertAt(300, 120, Raised(63.75, 2), 0, 0, 4);
            screen.AssertAt(100, 120, 0, Raised(127.5, 2), 0, 4);
        }

        [Test]
        public void ItIsSeenWhileALevelIsPrepared()
        {
            AddWall(100);
            AddWall(100, 100);
            screen.Add(0, 0, 320, 480, DrawnScreen.RED);
            for (int step = 0; step < 100 && !screen.Level.View.Prepare(screen.Level.Level, 0f); step++)
            {
                screen.DrawWithoutLevel();
                screen.AssertAt(100, 120, 'r');
                screen.AssertAt(300, 120, 'x');
            }

            screen.Draw();
            Assert.That((int)screen.At(300, 120).b, Is.GreaterThan(50));
        }

        // ---- Who sees it, and with which settings

        [Test]
        public void AnotherCameraDoesNotSeeIt()
        {
            AddWall(100);
            screen.Shown.Veil = new Vector4(0, 1, 0, 0.5f);
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            screen.AssertAt(200, 120, 'r');
            screen.Level.RenderWithAnother();
            screen.AssertAt(200, 120, 'b');
        }

        [TestCase(1, 1f)]
        [TestCase(4, 1f)]
        [TestCase(1, 2f)]
        [TestCase(4, 2f)]
        public void SquaresStaySquares(int samples, float scale)
        {
            WithPipeline(samples, scale, () =>
            {
                using var sharp = new DrawnScreen(1280, 960, samples);
                AddWall(sharp, 100, 255);
                sharp.Shown.Gamma = 1.4f;
                sharp.Add(DrawnScreen.Draw("rg", "wr"), 100, 100, 102, 102);
                sharp.Draw();
                for (int across = -1; across <= 4; across++)
                {
                    for (int down = -1; down <= 4; down++)
                    {
                        bool isIn = across >= 0 && across < 4 && down >= 0 && down < 4;
                        char letter = !isIn ? 'b' : down < 2 ? across < 2 ? 'r' : 'g' : across < 2 ? 'w' : 'r';
                        sharp.AssertAt(200 + across, 200 + down, letter);
                    }
                }
            });
        }

        [TestCase(1, 1f)]
        [TestCase(4, 1f)]
        [TestCase(1, 2f)]
        public void WhatLiesSideBySideLeavesNoPixelOutAndSharesNone(int samples, float scale)
        {
            WithPipeline(samples, scale, () =>
            {
                // The scale is 1.5, and the four meet in the middle of the pixel 311, 151.
                using var sides = new DrawnScreen(1280, 720, samples);
                var half = new Vector4(1, 1, 1, 0.5f);
                sides.Add(51, 51, 101, 101, half);
                sides.Add(101, 51, 151, 101, half);
                sides.Add(51, 101, 101, 151, half);
                sides.Add(101, 101, 151, 151, half);
                sides.Draw();
                for (int step = -4; step <= 4; step++)
                {
                    sides.AssertAt(311 + step, 151, 127.5, 127.5, 127.5);
                    sides.AssertAt(311, 151 + step, 127.5, 127.5, 127.5);
                }
            });
        }

        [TestCase(1)]
        [TestCase(4)]
        public void AnEdgeAslantIsSmoothWithSamplesAlone(int samples)
        {
            WithPipeline(samples, 1f, () =>
            {
                using var aslant = new DrawnScreen(samples: samples);
                CutoutCorner At(float left, float top) =>
                    new CutoutCorner(new System.Numerics.Vector2(left, top), DrawnScreen.RED);
                aslant.Cutouts.Add(new Cutout(
                    null, At(100, 100), At(300, 100), At(270, 300), At(100, 300), default, default));
                aslant.Draw();
                int between = aslant.Level.Count(color => color.r > 20 && color.r < 235);
                Assert.That(between, samples == 1 ? Is.Zero : Is.GreaterThan(20));
            });
        }

        [Test]
        public void ItIsSmoothByTheSizeOfThePictureAndNotByThatItIsDrawnIn()
        {
            // With the render scale 2 it is drawn in 1920 by 1440, which would be a whole scale.
            WithPipeline(1, 2f, () =>
            {
                using var smooth = new DrawnScreen(960, 720);
                smooth.Add(DrawnScreen.Draw("rg"), 0, 0, 80, 40);
                smooth.Draw();
                smooth.AssertAt(45, 30, 0.742 * 255, 0.258 * 255, 0, 5);
                smooth.AssertAt(75, 30, 0.242 * 255, 0.758 * 255, 0, 5);
            });
        }

        [TestCase(4, 1f)]
        [TestCase(1, 2f)]
        public void WhatIsFineIsSoWithEachSetting(int samples, float scale)
        {
            WithPipeline(samples, scale, () =>
            {
                using var fine = new DrawnScreen(960, 720, samples);
                InterfaceViewUnderTest.SetFine(fine.View, true);
                fine.Add(DrawnScreen.Draw("rg"), 1, 0, 81, 40);
                fine.Draw();
                fine.AssertAt(59, 18, 'r');
                fine.AssertAt(61, 18, 127.5, 127.5, 0, 6);
                fine.AssertAt(63, 18, 'g');
            });
        }

        [Test]
        public void ItStaysUntilTheNextShow()
        {
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            screen.Cutouts.Clear();
            screen.Level.Render();
            screen.AssertAt(200, 120, 'r');
            screen.Draw();
            screen.AssertAt(200, 120, 'x');
        }

        [Test]
        public void ItIsSeenWithoutALevel()
        {
            screen.Add(0, 0, 640, 240, DrawnScreen.RED);
            screen.Draw();
            screen.Level.View.Drop();
            screen.Add(0, 240, 640, 480, DrawnScreen.GREEN);
            screen.View.Show(screen.Shown);
            screen.Level.Render();
            screen.AssertAt(200, 60, 'r');
            screen.AssertAt(200, 180, 'g');
            screen.AssertAt(10, 120, 'x');
        }

        private void AddWall(float distance, byte blue = 255) => AddWall(screen, distance, blue);

        // Blue, and larger than what is seen of it.
        private static void AddWall(DrawnScreen screen, float distance, byte blue) => screen.Level.Map.Add(
            DrawnLevel.Look(screen.Level.Paint("blue", 0, 0, blue)),
            DrawnLevel.Wall(distance, distance * 2, -distance * 2, distance * 2, -distance * 2));

        // A thing in the last place of all that is seen through.
        private void AddGlass(float distance) => screen.Level.AddThing(
            MadeUpModel.With(
                new Pass(screen.Level.Paint("glass", 0, 100, 0), Blend.Adds, writesDepth: false), isSorted: true),
            new Vector3(distance, 0, 0));

        private static double Raised(double value, float gamma) => Math.Pow(value / 255, 1 / gamma) * 255;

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
    }
}
