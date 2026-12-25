using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How fast he goes on open ground, how he starts, stops and turns.</summary>
    public sealed class PaceTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(200)]
        public void HeRunsAtThreeTimesTheSpeedHeWalksAt(int framesPerSecond)
        {
            MadeUpWalk walk = OnOpenGround(framesPerSecond);
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(240f).Within(5f), "He runs.");

            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(80f).Within(5f), "He walks.");
        }

        [TestCase(MadeUpWalk.BACK)]
        [TestCase(MadeUpWalk.LEFT)]
        [TestCase(MadeUpWalk.RIGHT)]
        [TestCase(MadeUpWalk.FORWARD, MadeUpWalk.RIGHT)]
        public void HeIsAsFastWhicheverWayHeGoes(params string[] held)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(held).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(240f).Within(5f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(200)]
        public void HeIsAtFullSpeedSoon(int framesPerSecond)
        {
            MadeUpWalk running = OnOpenGround(framesPerSecond);
            running.Hold(MadeUpWalk.FORWARD);
            Assert.That(running.GoUntil(() => running.Speed > 228f), Is.EqualTo(0.15f).Within(0.035f), "He runs.");

            MadeUpWalk walking = OnOpenGround(framesPerSecond);
            walking.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY);
            Assert.That(walking.GoUntil(() => walking.Speed > 76f), Is.EqualTo(0.35f).Within(0.06f), "He walks.");
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(200)]
        public void HeComesToRestSoon(int framesPerSecond)
        {
            MadeUpWalk walk = OnOpenGround(framesPerSecond);
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            float from = walk.Leader.Place.X;
            Assert.That(
                walk.Hold().GoUntil(() => walk.Leader.Velocity == Vector3.Zero), Is.EqualTo(0.31f).Within(0.04f));
            Assert.That(walk.Leader.Place.X - from, Is.EqualTo(31f).Within(7f), "He ran.");

            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY).Go(1f);
            from = walk.Leader.Place.X;
            Assert.That(
                walk.Hold().GoUntil(() => walk.Leader.Velocity == Vector3.Zero), Is.EqualTo(0.13f).Within(0.03f));
            Assert.That(walk.Leader.Place.X - from, Is.EqualTo(5.5f).Within(2.5f), "He walked.");
        }

        [Test]
        public void HeStandsStillWhenNoKeyIsHeld()
        {
            MadeUpWalk walk = OnOpenGround();
            Vector3 place = walk.Go(0.5f).Leader.Place;
            walk.Yaw = 90f;
            Assert.That(walk.Go(1f).Leader.Place, Is.EqualTo(place));
            Assert.That(walk.Leader.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(walk.IsOnGround, Is.True);
        }

        [Test]
        public void ATurnTakesAMoment()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            float from = walk.Leader.Place.X;
            walk.Yaw = 90f;
            Assert.That(walk.GoUntil(() => walk.Leader.Velocity.Y > 228f), Is.EqualTo(0.145f).Within(0.035f));
            walk.Go(0.5f);
            Assert.That(walk.Leader.Place.X - from, Is.EqualTo(37f).Within(9f), "He is carried on a little.");
            Assert.That(walk.Leader.Velocity.X, Is.LessThan(15f));
        }

        [Test]
        public void TheSpeedIsInTheConsolesVariables()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Begin();
            walk.Settings.Set("cl_forwardspeed", "30");
            walk.Settings.Set("cl_sidespeed", "30");
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(90f).Within(4f));

            walk.Settings.Set("cl_forwardspeed", "0");
            walk.Settings.Set("cl_sidespeed", "0");
            walk.Go(1f);
            Assert.That(walk.Pace(), Is.LessThan(0.5f), "He cannot walk now.");
        }

        [Test]
        public void WhereAPlaceSlowsHimHeCreepsWhenHeWalks()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            walk.Settings.Set("cl_forwardspeed", "30");
            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(5f).Within(1.5f));
        }

        [Test]
        public void ThePlayerCanChooseToWalkAndRunWithTheKey()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Begin();
            walk.Settings.Set("cl_run", "0");
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(80f).Within(5f));

            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(240f).Within(5f));
        }

        [Test]
        public void ALongFrameTakesHimAsFarAsShortOnes()
        {
            MadeUpWalk walk = OnOpenGround(10);
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Pace(), Is.EqualTo(240f).Within(5f));
        }

        [Test]
        public void HeIsNotHeldUpByTheSeamsOfAFloor()
        {
            var tiles = new Solid[40];
            for (int tile = 0; tile < tiles.Length; tile++)
            {
                tiles[tile] = MadeUpSolids.Block(
                    new Vector3(-100f + tile * 32f, -200f, -16f), new Vector3(-68f + tile * 32f, 200f, 0f));
            }

            var walk = new MadeUpWalk(tiles);
            walk.Hold(MadeUpWalk.FORWARD).Go(0.5f);
            Assert.That(walk.Pace(2f), Is.EqualTo(240f).Within(4f));
        }

        [Test]
        public void AFrameLeavesNoGarbage()
        {
            var walk = new MadeUpWalk(
                MadeUpSolids.Floor(0f), MadeUpSolids.Wall(-20f, 40f),
                MadeUpSolids.Block(new Vector3(300f, -4000f, 0f), new Vector3(4000f, 4000f, 15f)));
            walk.AddZone(new Vector3(-100f, -4000f, 0f), new Vector3(4000f, 4000f, 100f));
            walk.Hold(MadeUpWalk.FORWARD).Go(2f);
            walk.At(0f, 0f);
            Assert.That(GarbageOf(walk, 300), Is.LessThan(1000));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long GarbageOf(MadeUpWalk walk, int frames)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < frames; frame++)
            {
                walk.Frame();
            }

            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        private static MadeUpWalk OnOpenGround(int framesPerSecond = 60) =>
            new MadeUpWalk(MadeUpSolids.Floor(0f)) { FramesPerSecond = framesPerSecond };
    }
}
