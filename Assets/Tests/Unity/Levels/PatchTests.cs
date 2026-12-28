using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>
    /// How one patch looks: spec.md, 1 and 2. A hundred units ahead of the eye the picture is 200 units wide and 150 high.
    /// </summary>
    public sealed class PatchTests
    {
        private const float AHEAD = 100;

        private static readonly Color32 RED = new Color32(200, 0, 0, 255);
        private static readonly Color32 BLUE = new Color32(0, 0, 200, 255);

        private DrawnLevel level;

        [SetUp]
        public void Begin() => level = new DrawnLevel();

        [TearDown]
        public void End() => level.Dispose();

        private List<Patch> Patches => level.Shown.Patches;

        // ---- Its colour

        [TestCase(PatchBlend.Adds)]
        [TestCase(PatchBlend.Mixes)]
        public void ItShowsItsPictureInItsColor(PatchBlend blend)
        {
            var paint = new PatchPaint(MadeUpPictures.Plain(new Color32(200, 100, 50, 255)), blend);
            Patches.Add(MadeUpPatches.Across(paint, AHEAD, new Vector4(0.5f, 1f, 0.2f, 1f)));
            AssertMiddle(100, 100, 10);
        }

        [TestCase(PatchBlend.Adds, 150, 100)]
        [TestCase(PatchBlend.Mixes, 125, 75)]
        public void ItsAlphaIsThatOfThePictureTimesItsOwn(PatchBlend blend, int red, int green)
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("grey", 100, 100, 100)), DrawnLevel.Wall(AHEAD + 20));
            var paint = new PatchPaint(MadeUpPictures.Plain(new Color32(200, 0, 0, 128)), blend);
            Patches.Add(MadeUpPatches.Across(paint, AHEAD, new Vector4(1f, 1f, 1f, 0.5f)));
            AssertMiddle(red, green, green);
        }

        [Test]
        public void WhatIsAddedStopsAtWhite()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("bright", 200, 100, 0)), DrawnLevel.Wall(AHEAD + 20));
            Patches.Add(MadeUpPatches.Across(
                MadeUpPatches.Bare(PatchBlend.Adds), AHEAD, new Vector4(0.5f, 0.5f, 0, 1)));
            AssertMiddle(255, 228, 0);
        }

        [Test]
        public void WithoutAPictureItIsItsColorAlone()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("grey", 100, 100, 100)), DrawnLevel.Wall(AHEAD + 20));
            Patches.Add(MadeUpPatches.Across(
                MadeUpPatches.Bare(PatchBlend.Mixes), AHEAD, new Vector4(0.8f, 0.4f, 0f, 0.5f)));
            AssertMiddle(152, 101, 50);
        }

        [Test]
        public void TheAlphaGoesEvenlyFromCornerToCorner()
        {
            Patches.Add(MadeUpPatches.Of(
                MadeUpPatches.Bare(PatchBlend.Adds), DrawnLevel.Wall(AHEAD), new Vector3(AHEAD, 0, 0),
                new Vector4(1f, 0f, 0f, 0.8f), alphas: new[] { 1f, 0f, 0f, 1f }));
            level.Draw();
            foreach (double across in new[] { 0.1, 0.25, 0.5, 0.8 })
            {
                DrawnLevel.AssertColor(level.At(across, 0.3), 204 * (1 - across), 0, 0);
            }
        }

        [Test]
        public void ItsTrianglesMeetFromTheFirstCornerToTheThird()
        {
            Patches.Add(MadeUpPatches.Of(
                MadeUpPatches.Bare(PatchBlend.Adds), DrawnLevel.Wall(AHEAD), new Vector3(AHEAD, 0, 0),
                new Vector4(1f, 0f, 0f, 0.8f), alphas: new[] { 1f, 0f, 1f, 0f }));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 204, 0, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.25), 102, 0, 0);
            DrawnLevel.AssertColor(level.At(0.25, 0.75), 102, 0, 0);
        }

        [Test]
        public void ItCanBeATriangle()
        {
            Vector3[] corners = DrawnLevel.Wall(AHEAD);
            corners[3] = corners[2];
            Patches.Add(MadeUpPatches.Of(new PatchPaint(MadeUpPictures.Plain(RED)), corners, null));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.8, 0.2), 200, 0, 0);
            DrawnLevel.AssertColor(level.At(0.2, 0.8), 0, 0, 0);
        }

        [Test]
        public void ItIsSeenFromBothSides()
        {
            Vector3[] corners = DrawnLevel.Wall(AHEAD).Reverse().ToArray();
            Patches.Add(MadeUpPatches.Of(new PatchPaint(MadeUpPictures.Plain(RED)), corners, null));
            AssertMiddle(200, 0, 0);
        }

        [TestCase(PatchBlend.Adds, 0.5)]
        [TestCase(PatchBlend.Mixes, 0.5)]
        public void TheFogLiesOverItBeforeItGoesIntoThePicture(PatchBlend blend, double alpha)
        {
            level.Map.Add(
                DrawnLevel.Look(level.Paint("grey", 100, 100, 100)), DrawnLevel.Wall(200, 200, -200, 200, -200));
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitZ);
            Patches.Add(MadeUpPatches.Across(MadeUpPatches.Bare(blend), AHEAD, new Vector4(0.8f, 0, 0, (float)alpha)));
            double kept = Math.Exp(-0.01 * AHEAD);
            double wall = Math.Exp(-0.01 * 200);
            double rest = blend == PatchBlend.Adds ? 1 : 1 - alpha;
            AssertMiddle(
                wall * 100 * rest + kept * 204 * alpha, wall * 100 * rest,
                Math.Min((wall * 100 + (1 - wall) * 255) * rest + (1 - kept) * 255 * alpha, 255));
        }

        [Test]
        public void OnePaintedOutsideTheFogKeepsItsColour()
        {
            level.Level.Weather.Fog = new Fog(0.02f, Vector3.UnitZ);
            var paint = new PatchPaint(null, PatchBlend.Mixes, isInFog: false);
            Patches.Add(MadeUpPatches.Across(paint, AHEAD, new Vector4(0.8f, 0, 0, 1)));
            AssertMiddle(204, 0, 0);
        }

        // It runs away from the eye, from 20 units ahead to 400, and ten units below it.
        [Test]
        public void TheFogIsWorkedOutForEachPixel()
        {
            const float DENSITY = 0.02f;
            level.Level.Weather.Fog = new Fog(DENSITY, Vector3.UnitZ);
            Patches.Add(MadeUpPatches.Of(
                MadeUpPatches.Bare(PatchBlend.Mixes), new[]
                {
                    new Vector3(400, 300, -10), new Vector3(400, -300, -10), new Vector3(20, -300, -10),
                    new Vector3(20, 300, -10),
                }, null, new Vector4(0.8f, 0, 0, 1)));
            level.Draw();
            foreach (int row in new[] { 64, 68, 74, 84, 96 })
            {
                double ahead = 10 / (((row + 0.5) / DrawnLevel.HEIGHT - 0.5) * 1.5);
                double kept = Math.Exp(-DENSITY * ahead);
                DrawnLevel.AssertColor(
                    level.At(DrawnLevel.WIDTH / 2, row), 204 * kept, 0, 255 * (1 - kept), about: $"{ahead:0} ahead");
            }
        }

        [Test]
        public void TheGammaOfTheFinishedPictureLiesOverIt()
        {
            level.Shown.Gamma = 1.4f;
            Patches.Add(MadeUpPatches.Across(new PatchPaint(MadeUpPictures.Plain(RED)), AHEAD));
            AssertMiddle(Math.Pow(200 / 255.0, 1 / 1.4) * 255, 0, 0);
        }

        // ---- Its picture

        [TestCase(false)]
        [TestCase(true)]
        public void EachCornerHasItsPlaceOnThePicture(bool isRepeated)
        {
            var paint = new PatchPaint(MadeUpPictures.Places(), isRepeated: isRepeated);
            Patches.Add(MadeUpPatches.Across(paint, AHEAD));
            level.Draw();
            foreach ((double across, double down) in new[] { (0.1, 0.2), (0.9, 0.3), (0.7, 0.9), (0.2, 0.7) })
            {
                DrawnLevel.AssertColor(level.At(across, down), across * 255, down * 255, 0, tolerance: 4);
            }

            // Turned by a quarter, and only a part of it.
            Patches.Clear();
            Patches.Add(MadeUpPatches.Of(paint, DrawnLevel.Wall(AHEAD), null, part: new[]
            {
                new Vector2(0.25f, 0.75f), new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.25f),
                new Vector2(0.75f, 0.75f),
            }));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.2, 0.4), (0.25 + 0.4 / 2) * 255, (0.75 - 0.2 / 2) * 255, 0, tolerance: 4);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BeyondItsEdgesItIsRepeatedOrGoesOn(bool isRepeated)
        {
            var paint = new PatchPaint(MadeUpPictures.Stripes(64, RED, BLUE), isRepeated: isRepeated);
            Patches.Add(MadeUpPatches.Of(paint, DrawnLevel.Wall(AHEAD), null, part: new[]
            {
                new Vector2(-1, 0), new Vector2(2, 0), new Vector2(2, 1), new Vector2(-1, 1),
            }));
            level.Draw();
            AssertStripe(-0.25, isRepeated);
            AssertStripe(0.25, false);
            AssertStripe(0.75, true);
            AssertStripe(1.25, !isRepeated);

            void AssertStripe(double part, bool isBlue) => DrawnLevel.AssertColor(
                level.At((part + 1) / 3, 0.5), isBlue ? 0 : 200, 0, isBlue ? 200 : 0);
        }

        [Test]
        public void ItIsBlendedBetweenItsPixels()
        {
            Patches.Add(MadeUpPatches.Across(new PatchPaint(MadeUpPictures.Stripes(2, RED, BLUE)), AHEAD));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.1, 0.5), 200, 0, 0);
            DrawnLevel.AssertColor(level.Middle, 100, 0, 100);
            DrawnLevel.AssertColor(level.At(0.375, 0.5), 150, 0, 50);
        }

        // Eight pixels of the picture lie on each that is seen, and the eye meets the two bright ones in their middle.
        [TestCase(false)]
        [TestCase(true)]
        public void OneThatIsRepeatedHasSmallerCopiesForTheDistance(bool isRepeated)
        {
            Picture lines = MadeUpPictures.Of(64, 64, (across, down) =>
                across % 8 == 3 || across % 8 == 4 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255));
            Patches.Add(MadeUpPatches.Of(
                new PatchPaint(lines, isRepeated: isRepeated), DrawnLevel.Wall(AHEAD, 5, -5, 5, -5), null));
            level.Draw();
            Assert.That((int)level.Middle.r, isRepeated ? Is.InRange(30, 100) : Is.GreaterThan(200));
        }

        [Test]
        public void OnePictureCanBeShownInBothWays()
        {
            Picture stripes = MadeUpPictures.Stripes(64, RED, BLUE);
            Vector2[] beyond =
                { new Vector2(1, 0), new Vector2(1.5f, 0), new Vector2(1.5f, 1), new Vector2(1, 1) };
            foreach (bool isRepeated in new[] { true, false })
            {
                Vector3[] corners = DrawnLevel.Wall(AHEAD, isRepeated ? 100 : 0, isRepeated ? 0 : -100);
                Patches.Add(MadeUpPatches.Of(
                    new PatchPaint(stripes, isRepeated: isRepeated), corners, null, part: beyond));
            }

            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 200, 0, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 0, 0, 200);
        }

        // The player's choice for what is seen at a slant changes only those that are repeated. The lines of the left half
        // run away from the eye, and those of the right half across.
        [TestCase(false)]
        [TestCase(true)]
        public void ThePlayerChoosesHowSharpItIsAtASlantOnlyWhenItIsRepeated(bool isRepeated)
        {
            Picture lines = MadeUpPictures.Of(64, 64, (across, down) => (across < 32 ? across : down) % 8 < 4
                ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255));
            Patches.Add(MadeUpPatches.Of(new PatchPaint(lines, isRepeated: isRepeated), new[]
            {
                new Vector3(400, 300, -10), new Vector3(400, -300, -10), new Vector3(20, -300, -10),
                new Vector3(20, 300, -10),
            }, null));
            AnisotropicFiltering before = QualitySettings.anisotropicFiltering;
            try
            {
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                byte[] plain = Reds();
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                int most = Reds().Zip(plain, (sharp, usual) => Math.Abs(sharp - usual)).Max();
                Assert.That(most, isRepeated ? Is.GreaterThan(60) : Is.LessThan(3));
            }
            finally
            {
                QualitySettings.anisotropicFiltering = before;
            }

            byte[] Reds()
            {
                level.Draw();
                return Enumerable.Range(0, DrawnLevel.WIDTH * DrawnLevel.HEIGHT).Select(
                    pixel => level.At(pixel % DrawnLevel.WIDTH, pixel / DrawnLevel.WIDTH).r).ToArray();
            }
        }

        private void AssertMiddle(double red, double green, double blue)
        {
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, red, green, blue);
        }
    }
}
