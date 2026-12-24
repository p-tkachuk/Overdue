using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Profiling;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>What a frame costs: spec.md, 12.</summary>
    public sealed class LevelViewCostTests
    {
        private const int FRAMES = 100;

        // Of memory in all these frames: a list may still grow once or twice.
        private const int MOST_ASKED_FOR = 10;

        private object kept;

        [Test]
        public void AnotherEyeAndTimeLeaveNoGarbage()
        {
            using DrawnLevel level = WithAllKinds();
            Warm(level);
            Assert.That(CountGarbage(() => ShowOften(level)), Is.LessThan(MOST_ASKED_FOR));
        }

        [Test]
        public void AStepOfTheLightsLeavesNoGarbage()
        {
            using DrawnLevel level = LevelViewTests.Large();
            level.Map.Flickering = level.Map.Faces.Take(200).ToArray();
            Warm(level);
            int paints = level.Map.Paints;
            Assert.That(CountGarbage(() => ShowOften(level)), Is.LessThan(MOST_ASKED_FOR));
            Assert.That(level.Map.Paints - paints, Is.EqualTo(200 * FRAMES));
        }

        [Test]
        public void FacesThatLookTheSameAreDrawnTogether()
        {
            int before = CountRenderers();
            using DrawnLevel level = LevelViewTests.Large();
            level.Draw();
            Assert.That(CountRenderers() - before, Is.LessThan(100),
                $"for {LevelViewTests.MANY} faces with three looks");
        }

        // Also those that are hidden from the Editor's lists.
        private static int CountRenderers() => Resources.FindObjectsOfTypeAll<Renderer>().Count(one => one.enabled);

        private static void Warm(DrawnLevel level)
        {
            level.Prepare();
            level.Map.AskedBoxes.Capacity = 10 * FRAMES;
            ShowOften(level);
            level.Map.AskedBoxes.Clear();
        }

        private static void ShowOften(DrawnLevel level)
        {
            for (int frame = 0; frame < FRAMES; frame++)
            {
                level.Level.Ticks = frame;
                level.Level.Lights.Step = frame;
                level.Level.Weather.SkySeconds = frame * 0.1;
                level.Shown.Eye = new Eye(new Vector3(frame % 7, 0, 0), new Vector3(0, frame % 5, 0), 90);
                level.View.Show(level.Shown, 0.5f);
            }
        }

        // How often memory is asked for on this thread. It is Unity that counts: the methods of GC always say 0 here.
        private int CountGarbage(Action act)
        {
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            kept = new byte[1];
            act();
            recorder.enabled = false;
            Assert.That(recorder.sampleBlockCount, Is.GreaterThan(0), "Nothing is counted at all.");
            return recorder.sampleBlockCount - 1;
        }

        // The large level, and one of each kind of thing that changes with the time.
        private static DrawnLevel WithAllKinds()
        {
            DrawnLevel level = LevelViewTests.Large();
            level.Paint("glass", 0, 0, 255, 128);
            Entity door = level.AddThing(level.Map.AddBody(Vector3.Zero, new Vector3(10, 10, 10)));
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(90, 10, 0, 10, 0), body: door.Look.Body);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(80, 10, 0, 10, 0));
            level.Map.Add(DrawnLevel.Look("red", drift: 1f), DrawnLevel.Wall(80, 20, 10, 10, 0));
            level.Map.Add(
                new Surface(new[] { "red", "green" }, 5f, Cover.Solid, 1f, 1f, 0f, false, 0f, false),
                DrawnLevel.Wall(80, 30, 20, 10, 0));
            level.Map.Add(
                new Surface(new[] { "green" }, 0f, Cover.Solid, 0.5f, 1f, 0.5f, true, 1f, true),
                DrawnLevel.Wall(80, 40, 30, 10, 0));
            level.Map.Fogs = new[]
            {
                new FogBody(1, Vector3.One, DrawnLevel.Wall(50).Select(place => new FogCorner(place, 0.5f)).ToArray(),
                    new[] { 0, 1, 2 }, 0.1f, new[] { 0f, 0.1f, 0.2f }),
            };
            SkyCorner Corner(float y, float z) =>
                new SkyCorner(new Vector3(1000, y, z), new Vector2((1000 - y) / 2000, (1000 - z) / 2000));
            level.Map.SkyPieces.Add(new SkyPiece(
                1, Corner(1000, 1000), Corner(-1000, 1000), Corner(-1000, -1000), Corner(1000, -1000)));
            level.SetSky(2f, Vector3.UnitZ, "red", "green", "red", "green", "red", "green");
            level.Level.Weather.Fog = new Fog(0.001f, Vector3.One);
            level.Level.OpenPassages.Add(1);
            return level;
        }
    }
}
