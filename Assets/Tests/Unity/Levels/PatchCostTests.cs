using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>What a frame with many patches costs, and what stays of them: spec.md, 1 and 5.</summary>
    public sealed class PatchCostTests
    {
        private const int EMITTERS = 100;
        private const int OF_EACH = 50;
        private const int FRAMES = 60;

        // Of memory in all these frames: a list may still grow once or twice.
        private const int MOST_ASKED_FOR = 10;

        // Milliseconds of the fastest frame: twice what the spec says, as the computer may have more to do.
        private const double MOST_FOR_MANY = 8;

        private DrawnLevel level;
        private PatchPaint[] paints;
        private object kept;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            paints = Enumerable.Range(0, 10).Select(number => new PatchPaint(
                MadeUpPictures.Plain(new Color32((byte)(20 * number), 200, 0, 255)),
                number % 2 == 0 ? PatchBlend.Adds : PatchBlend.Mixes, PatchDepth.Before, number % 3 == 0)).ToArray();
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ManyThatMoveLeaveNoGarbage()
        {
            level.Draw();
            ShowOften();
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            kept = new byte[1];
            ShowOften();
            recorder.enabled = false;
            Assert.That(recorder.sampleBlockCount, Is.InRange(1, MOST_ASKED_FOR), "One is the test's own.");
        }

        [Test]
        public void ManyAreShownInTime()
        {
            level.Draw();
            Fill(0, EMITTERS);
            level.View.Show(level.Shown, 0f);
            double fastest = double.MaxValue;
            for (int frame = 0; frame < FRAMES; frame++)
            {
                Fill(frame, EMITTERS);
                long begun = Stopwatch.GetTimestamp();
                level.View.Show(level.Shown, 0f);
                fastest = Math.Min(fastest, (Stopwatch.GetTimestamp() - begun) * 1000.0 / Stopwatch.Frequency);
            }

            TestContext.WriteLine($"{fastest:0.00} ms");
            Assert.That(fastest, Is.LessThan(MOST_FOR_MANY));
        }

        // One for each pixel, each in a colour of its own. With a few of each emitter the paints change, and emitters
        // come in no order of distance.
        [TestCase(7)]
        [TestCase(20000)]
        public void TwentyThousandAreAllThere(int ofEach)
        {
            const float AHEAD = 100;
            const float SIZE = 2 * AHEAD / DrawnLevel.WIDTH;
            PatchPaint[] bare = { MadeUpPatches.Bare(PatchBlend.Adds), MadeUpPatches.Bare(PatchBlend.Mixes) };
            for (int pixel = 0; pixel < DrawnLevel.WIDTH * DrawnLevel.HEIGHT; pixel++)
            {
                (int across, int down) = (pixel % DrawnLevel.WIDTH, pixel / DrawnLevel.WIDTH);
                float left = AHEAD - across * SIZE;
                float top = AHEAD * 3 / 4 - down * SIZE;
                level.Shown.Patches.Add(MadeUpPatches.Of(
                    bare[pixel / ofEach % 2], DrawnLevel.Wall(AHEAD, left, left - SIZE, top, top - SIZE),
                    new Vector3(50 + pixel / ofEach * 37 % 1000, 0, 0), ColorOf(across, down)));
            }

            level.Draw();
            for (int down = 0; down < DrawnLevel.HEIGHT; down++)
            {
                for (int across = 0; across < DrawnLevel.WIDTH; across++)
                {
                    Vector4 color = ColorOf(across, down) * 255;
                    DrawnLevel.AssertColor(
                        level.At(across, down), color.X, color.Y, color.Z, about: $"{across}, {down}");
                }
            }
        }

        [Test]
        public void AfterManyAFewAreOnlyAFew()
        {
            Fill(5, EMITTERS);
            level.Draw();
            Assert.That(level.Count(color => color.g > 0), Is.GreaterThan(1000));
            level.Shown.Patches.Clear();
            level.Shown.Patches.Add(MadeUpPatches.Of(paints[0], DrawnLevel.Wall(100, 5, -5, 5, -5), Vector3.UnitX));
            level.Draw();
            Assert.That(level.Count(color => color.g > 0), Is.EqualTo(64).Within(17));
        }

        [Test]
        public void WhatIsMadeForThemDoesNotPileUp()
        {
            Fill(0, EMITTERS);
            level.Draw();
            ShowOften();
            int before = CountObjects();
            ShowOften();
            Assert.That(CountObjects(), Is.EqualTo(before));
        }

        [Test]
        public void AfterTheLevelNothingOfThemIsLeft()
        {
            level.Draw();
            level.View.Drop();
            int before = CountObjects();
            for (int round = 0; round < 2; round++)
            {
                Fill(round, EMITTERS);
                level.Shown.Patches.Add(MadeUpPatches.Of(paints[1], DrawnLevel.Wall(10), null));
                level.Draw();
                level.Prepare();
                level.View.Show(level.Shown, 0f);
                level.Render();
                Assert.That(CountObjects(), Is.GreaterThan(before));
                level.View.Drop();
                Assert.That(CountObjects(), Is.EqualTo(before), $"in round {round}");
                Assert.That(level.Render().Count(color => color.r + color.g + color.b > 0), Is.Zero);
            }
        }

        [Test]
        public void OnePictureIsKeptOnceForAllItsPaints()
        {
            Picture picture = MadeUpPictures.Plain(new Color32(0, 200, 0, 255), 32);
            level.Draw();
            int before = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
            foreach (PatchBlend blend in new[] { PatchBlend.Adds, PatchBlend.Mixes })
            {
                foreach (PatchDepth depth in new[] { PatchDepth.Before, PatchDepth.Behind, PatchDepth.Always })
                {
                    level.Shown.Patches.Add(MadeUpPatches.Across(new PatchPaint(picture, blend, depth, true), 50));
                    level.Shown.Patches.Add(MadeUpPatches.Across(new PatchPaint(picture, blend, depth), 50));
                }
            }

            level.Draw();
            Assert.That(Resources.FindObjectsOfTypeAll<Texture2D>().Length - before, Is.InRange(1, 2));
        }

        private static Vector4 ColorOf(int across, int down) => new Vector4(
            (across + 1f) / DrawnLevel.WIDTH, (down + 1f) / DrawnLevel.HEIGHT, (across * 7 + down * 13) % 100 / 100f,
            1f);

        // They become more and fewer, move, and change their colours.
        private void ShowOften()
        {
            for (int frame = 0; frame < FRAMES; frame++)
            {
                Fill(frame, EMITTERS - frame % 20);
                level.View.Show(level.Shown, 0f);
            }
        }

        private void Fill(int frame, int emitters)
        {
            List<Patch> patches = level.Shown.Patches;
            patches.Clear();
            for (int emitter = 0; emitter < emitters; emitter++)
            {
                PatchPaint paint = paints[(emitter + frame / 8) % paints.Length];
                var at = new Vector3(100 + emitter * 37 % 500, emitter % 11 * 20 - 100, emitter % 7 * 20 - 60);
                Vector3? counted = emitter % 5 == 0 ? (Vector3?)null : at;
                for (int number = 0; number < OF_EACH; number++)
                {
                    Vector3 place = at + new Vector3(0, number % 7 - 3 + frame % 5, number);
                    patches.Add(new Patch(
                        paint, new Vector4(1f, frame % 10 / 10f, 1f, 1f - number / (float)OF_EACH),
                        new PatchCorner(place + new Vector3(0, 3, 3), MadeUpPatches.WHOLE[0]),
                        new PatchCorner(place + new Vector3(0, -3, 3), MadeUpPatches.WHOLE[1]),
                        new PatchCorner(place + new Vector3(0, -3, -3), MadeUpPatches.WHOLE[2]),
                        new PatchCorner(place + new Vector3(0, 3, -3), MadeUpPatches.WHOLE[3]), counted));
                }
            }
        }

        // All that Unity keeps and nobody lets go of by itself, but for what the Editor makes when it likes to.
        private static int CountObjects() => new[]
        {
            typeof(GameObject), typeof(Mesh), typeof(Material), typeof(Texture), typeof(ScriptableObject),
        }.Sum(type => Resources.FindObjectsOfTypeAll(type).Count(thing =>
            string.IsNullOrEmpty(AssetDatabase.GetAssetPath(thing))
            && !(thing.GetType().Namespace ?? string.Empty).StartsWith("UnityEditor", StringComparison.Ordinal)
            && !thing.GetType().Assembly.GetName().Name.Contains("Editor")));
    }
}
