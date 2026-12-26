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
    /// Where one patch is seen, and when: spec.md, 3. A hundred units ahead of the eye the picture is 200 units wide and
    /// 150 high.
    /// </summary>
    public sealed class PatchPlaceTests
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

        // ---- Where it is seen

        // A crate stands on the left at a distance of 50, and nothing on the right.
        [TestCase(PatchDepth.Before, 100f, false, true)]
        [TestCase(PatchDepth.Behind, 100f, true, false)]
        [TestCase(PatchDepth.Always, 100f, true, true)]
        [TestCase(PatchDepth.Before, 40f, true, true)]
        [TestCase(PatchDepth.Behind, 40f, false, false)]
        [TestCase(PatchDepth.Always, 40f, true, true)]
        [TestCase(PatchDepth.InFront, 100f, false, true)]
        [TestCase(PatchDepth.InFront, 40f, true, true)]
        public void ItIsSeenByWhatIsNearer(PatchDepth depth, float distance, bool onLeft, bool onRight) =>
            CheckDepth(level, depth, distance, onLeft, onRight);

        [TestCase(4, 1f)]
        [TestCase(1, 2f)]
        [TestCase(4, 2f)]
        public void ItIsSeenByWhatIsNearerInFinerPicturesToo(int samples, float scale)
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            (int samplesBefore, float scaleBefore) = (pipeline.msaaSampleCount, pipeline.renderScale);
            try
            {
                (pipeline.msaaSampleCount, pipeline.renderScale) = (samples, scale);
                foreach (PatchDepth depth in new[] { PatchDepth.Before, PatchDepth.InFront, PatchDepth.Behind })
                {
                    using var fine = new DrawnLevel(samples: samples);
                    CheckDepth(fine, depth, 100, depth == PatchDepth.Behind, depth != PatchDepth.Behind);
                }
            }
            finally
            {
                (pipeline.msaaSampleCount, pipeline.renderScale) = (samplesBefore, scaleBefore);
            }
        }

        private static void CheckDepth(DrawnLevel level, PatchDepth depth, float distance, bool onLeft, bool onRight)
        {
            level.AddThing(MadeUpModel.Showing(level.Paint("green", 0, 200, 0)), new Vector3(50, 25, 0));
            level.Shown.Patches.Add(MadeUpPatches.Across(
                new PatchPaint(MadeUpPictures.Plain(RED), PatchBlend.Mixes, depth), distance));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), onLeft ? 200 : 0, onLeft ? 0 : 200, 0, about: "left");
            DrawnLevel.AssertColor(level.At(0.75, 0.5), onRight ? 200 : 0, 0, 0, about: "right");
        }

        [TestCase(PatchDepth.Before, true)]
        [TestCase(PatchDepth.InFront, false)]
        [TestCase(PatchDepth.Behind, false)]
        [TestCase(PatchDepth.Always, true)]
        public void WhereSomethingIsJustAsNear(PatchDepth depth, bool isSeen)
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("green", 0, 200, 0)), DrawnLevel.Wall(100));
            Patches.Add(MadeUpPatches.Across(
                new PatchPaint(MadeUpPictures.Plain(RED), PatchBlend.Mixes, depth), 100));
            AssertMiddle(isSeen ? 200 : 0, isSeen ? 0 : 200, 0);
        }

        // The thing counts as nearer than the patch, and is drawn later, but stands farther away.
        [TestCase(PatchDepth.Before)]
        [TestCase(PatchDepth.InFront)]
        [TestCase(PatchDepth.Always)]
        public void ItHidesNothing(PatchDepth depth)
        {
            var paint = new PatchPaint(MadeUpPictures.Plain(RED), PatchBlend.Mixes, depth);
            Patches.Add(MadeUpPatches.Of(paint, DrawnLevel.Wall(40), new Vector3(300, 0, 0)));
            Entity glass = level.AddThing(MadeUpModel.Showing(level.Paint("green", 0, 200, 0)), new Vector3(60, 0, 0));
            glass.Look.Blend = Overdue.Models.Blend.Adds;
            glass.Look.Alpha = 1f;
            AssertMiddle(200, 200, 0);
        }

        [Test]
        public void TheSightIsNotAskedAboutIt()
        {
            level.Map.SeesBox = (lowest, highest) => false;
            Patches.Add(MadeUpPatches.Across(new PatchPaint(MadeUpPictures.Plain(RED)), AHEAD));
            AssertMiddle(200, 0, 0);
            Assert.That(level.Map.AskedBoxes, Is.Empty);
        }

        [Test]
        public void ItIsSeenAlsoWhenThePlaceItCountsAsIsBehindTheEye()
        {
            Patches.Add(MadeUpPatches.Of(
                new PatchPaint(MadeUpPictures.Plain(RED)), DrawnLevel.Wall(AHEAD), new Vector3(-500, 0, 0)));
            AssertMiddle(200, 0, 0);
        }

        // ---- From frame to frame

        [Test]
        public void ItIsSeenInTheFrameInWhichItComesAndNotLonger()
        {
            AssertMiddle(0, 0, 0);
            Patches.Add(MadeUpPatches.Across(new PatchPaint(MadeUpPictures.Plain(RED)), AHEAD));
            AssertMiddle(200, 0, 0);
            Patches.Clear();
            Patches.Add(MadeUpPatches.Across(new PatchPaint(MadeUpPictures.Plain(BLUE)), AHEAD));
            AssertMiddle(0, 0, 200);
            Patches.Clear();
            AssertMiddle(0, 0, 0);
        }

        [Test]
        public void TheListIsReadOnlyAsItIsShown()
        {
            Patches.Add(MadeUpPatches.Across(new PatchPaint(MadeUpPictures.Plain(RED)), AHEAD));
            level.Draw();
            Patches.Clear();
            level.Render();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
        }

        [Test]
        public void TheTimeBetweenTwoTicksDoesNotMoveIt()
        {
            Patches.Add(MadeUpPatches.Of(
                new PatchPaint(MadeUpPictures.Plain(RED)), DrawnLevel.Wall(AHEAD, 10, -10, 10, -10), null));
            level.Draw();
            int seen = level.Count(color => color.r > 0);
            Assert.That(seen, Is.EqualTo(16 * 16).Within(33));
            level.Draw(0.7f);
            Assert.That(level.Count(color => color.r > 0), Is.EqualTo(seen));
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
        }

        private void AssertMiddle(double red, double green, double blue)
        {
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, red, green, blue);
        }
    }
}
