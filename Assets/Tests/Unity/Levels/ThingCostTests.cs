using System;
using System.Diagnostics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine.Profiling;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>What a frame with people and things costs: spec.md, 9.</summary>
    public sealed class ThingCostTests
    {
        private const int FRAMES = 100;

        // Of memory in all these frames: a list may still grow once or twice.
        private const int MOST_ASKED_FOR = 10;

        // Milliseconds of the fastest frame, so that it does not count what else the computer has to do.
        private const double MOST_FOR_A_FULL_LEVEL = 15;

        private DrawnLevel level;
        private object kept;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Paint("red", 200, 0, 0);
            level.Paint("green", 0, 200, 0);
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ThingsThatMoveLeaveNoGarbage()
        {
            using DrawnLevel crowded = CrowdedLevels.Crowded();
            crowded.Prepare();
            crowded.Map.AskedBoxes.Capacity = 100 * FRAMES;
            crowded.Models.Asked.Capacity = 100 * FRAMES;
            ShowOften(crowded);
            crowded.Map.AskedBoxes.Clear();
            crowded.Models.Asked.Clear();
            Assert.That(CountGarbage(() => ShowOften(crowded)), Is.LessThan(MOST_ASKED_FOR));
        }

        [Test]
        public void AFullLevelIsShownInTime()
        {
            using DrawnLevel full = CrowdedLevels.Full();
            full.Prepare();
            double fastest = double.MaxValue;
            for (int frame = 0; frame < FRAMES; frame++)
            {
                full.Level.Ticks++;
                MoveAll(full, frame);
                full.Shown.Eye = new Eye(new Vector3(frame % 7, 0, 0), new Vector3(0, frame % 5, 0), 90f);
                long begun = Stopwatch.GetTimestamp();
                full.View.Show(full.Shown, 0.5f);
                fastest = Math.Min(fastest, (Stopwatch.GetTimestamp() - begun) * 1000.0 / Stopwatch.Frequency);
            }

            TestContext.WriteLine($"{fastest:0.00} ms");
            Assert.That(fastest, Is.LessThan(MOST_FOR_A_FULL_LEVEL));
        }

        [Test]
        public void WhoStandsStillIsNotPosedOrLitAgain()
        {
            MadeUpModel model = MadeUpModel.Showing("red");
            for (int number = 0; number < 10; number++)
            {
                level.AddThing(model, new Vector3(50 + number, 0, 0));
            }

            level.Draw();
            int poses = model.Poses;
            int lights = level.Lights.Asked;
            level.Level.Ticks = 3;
            level.Draw(0.5f);
            level.Draw(0.7f);
            Assert.That(model.Poses, Is.EqualTo(poses));
            Assert.That(level.Lights.Asked, Is.EqualTo(lights));
        }

        [Test]
        public void WhatIsNotSeenIsNotPosedAllTheTime()
        {
            MadeUpModel model = CrowdedLevels.Moving();
            Entity thing = level.AddThing(model, new Vector3(50, 0, 0));
            level.Map.SeesBox = (lowest, highest) => false;
            level.Draw();
            int poses = model.Poses;
            for (int frame = 1; frame < FRAMES; frame++)
            {
                thing.Look.Moment = new Moment(0, 1, frame / (float)FRAMES);
                level.View.Show(level.Shown, 0f);
            }

            Assert.That(model.Poses - poses, Is.LessThan(2));
        }

        private static void MoveAll(DrawnLevel full, int frame)
        {
            foreach (Entity thing in full.Level.Entities)
            {
                thing.MoveTo(thing.Place + new Vector3(0, frame % 2 == 0 ? 1 : -1, 0), new Vector3(0, frame % 9, 0));
                thing.Look.Moment = new Moment(0, 1, frame % 10 / 10f);
                thing.Look.Face[0] = frame % 5 / 5f;
            }
        }

        // Everybody walks, turns, moves their face, fades, glows, and gets other light; two are too near now and then.
        private static void ShowOften(DrawnLevel crowded)
        {
            Entity[] nobody = Array.Empty<Entity>();
            Entity[] tooNear = { crowded.Level.Entities[0], crowded.Level.Entities[2] };
            for (int frame = 0; frame < FRAMES; frame++)
            {
                crowded.Level.Ticks++;
                for (int index = 0; index < crowded.Level.Entities.Count; index++)
                {
                    Entity thing = crowded.Level.Entities[index];
                    thing.MoveTo(
                        thing.Place + new Vector3(0, frame % 2 == 0 ? 1 : -1, 0), new Vector3(0, frame % 9, 0));
                    thing.Look.Moment = new Moment(0, 1, frame % 10 / 10f);
                    thing.Look.Face[0] = frame % 5 / 5f;
                    thing.Look.Alpha = frame % 20 / 20f;
                    thing.Look.Glow = frame % 30 / 30f;
                    thing.Look.SquareColor = new Vector3(frame % 3 / 3f);
                    thing.Look.IsHidden = index % 8 == 7 && frame % 4 == 0;
                }

                crowded.Shown.Near = frame % 6 < 3 ? tooNear : nobody;
                crowded.View.Show(crowded.Shown, 0.5f);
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
    }
}
