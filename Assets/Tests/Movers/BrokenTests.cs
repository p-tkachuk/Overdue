using System;
using System.Diagnostics;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What no level should do, and how fast it is when there is a lot to do.</summary>
    public sealed class BrokenTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [TestCase("func_door", "angle", "x", "speed", "fast")]
        [TestCase("func_door", "wait", "?", "lip", "")]
        [TestCase("func_door_rotating", "distance", "far", "spawnflags", "all")]
        [TestCase("func_train", "target", "nowhere", "spawnflags", "1")]
        [TestCase("func_train", "speed", "")]
        [TestCase("func_rotating", "speed", "0", "spawnflags", "1")]
        [TestCase("func_wall", "spawnflags", "-")]
        [TestCase("func_areaportal", "style", "none")]
        public void WordsWithoutSenseStopNothing(string name, params string[] words)
        {
            Entity entity = level.Add(name, words);

            level.Use(entity);
            level.Pass(20);
        }

        [Test]
        public void DoorsThatNameEachOtherComeToAnEnd()
        {
            Entity first = level.AddDoor("targetname", "one", "target", "two", "spawnflags", "32");
            level.AddDoor("targetname", "two", "target", "one", "spawnflags", "32");

            level.Use(first);
            level.Pass(20);
        }

        [Test]
        public void WhatIsTakenOutOfTheLevelIsNotMissed()
        {
            Entity gone = level.AddDoor("targetname", "gate", "noise", "gone.wav");
            Entity left = level.AddDoor("targetname", "gate", "noise", "left.wav");
            level.Pass(1);
            level.Level.Remove(gone);

            level.Run.UseNamed("gate");
            level.Pass(20);

            Assert.That(left.Place, Is.Not.EqualTo(Vector3.Zero));
            Assert.That(level.Machine.Heard, Has.Some.EqualTo((left, "left.wav")));
            Assert.That(level.Machine.Heard, Has.All.Matches<(Entity Source, string Name)>(one => one.Source == left));
        }

        [Test]
        public void CornersAtOnePlaceComeToAnEnd()
        {
            Entity first = level.AddCorner("one", Vector3.Zero, "target", "two");
            level.AddCorner("two", Vector3.Zero, "target", "one");
            level.AddTrain(first);

            level.Pass(20);
        }

        [Test]
        public void ManyTrainsAreNoTrouble()
        {
            const int TRAINS = 40;
            const int OTHERS = 1200;
            const int TICKS = 1000;
            for (int index = 0; index < TRAINS; index++)
            {
                Entity corner = level.AddCorner($"a{index}", new Vector3(0f, 200f * index, 0f), "target", $"b{index}");
                level.AddCorner($"b{index}", new Vector3(500f, 200f * index, 0f), "target", $"a{index}");
                level.AddTrain(corner);
            }

            for (int index = 0; index < OTHERS; index++)
            {
                level.AddDoor("targetname", $"door{index}");
            }

            level.Pass(TICKS);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Stopwatch clock = Stopwatch.StartNew();
            level.Pass(TICKS);
            clock.Stop();

            // The made-up space goes through all entities each time that it is asked, so there is more time here than
            // the spec gives. The made-up level's own way through them makes a few objects in each tick.
            Assert.That(clock.Elapsed.TotalMilliseconds / TICKS, Is.LessThan(3.0), "milliseconds in a tick");
            long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / TICKS;
            Assert.That(bytes, Is.LessThan(4000), "bytes in a tick");
        }
    }
}
