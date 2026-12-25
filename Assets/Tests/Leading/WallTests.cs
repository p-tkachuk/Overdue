using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>What a wall does to him.</summary>
    public sealed class WallTests
    {
        private static readonly int[] RATES = { 30, 60, 200 };

        [TestCase(10f, 225f, 265f)]
        [TestCase(30f, 210f, 265f)]
        [TestCase(36f, 175f, 225f)]
        [TestCase(45f, 115f, 165f)]
        [TestCase(60f, 0f, 45f)]
        [TestCase(80f, 0f, 20f)]
        public void HeRunsAlongAWallTheSlowerTheStraighterHeRunsAtIt(float angle, float least, float most) =>
            AssertPaces(angle, least, most, MadeUpWalk.FORWARD);

        [TestCase(10f, 70f, 95f)]
        [TestCase(16f, 70f, 95f)]
        [TestCase(30f, 0f, 30f)]
        [TestCase(60f, 0f, 15f)]
        public void HeWalksAlongAWallOnlyAtAFlatAngle(float angle, float least, float most) =>
            AssertPaces(angle, least, most, MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY);

        [TestCase(30f, 156f)]
        [TestCase(45f, 110f)]
        [TestCase(60f, 68f)]
        public void HeKeepsAShareOfHisSpeedWhenHeRunsIntoAWall(float angle, float kept)
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f), MadeUpSolids.Wall(-angle, 100f))
            {
                FramesPerSecond = 200,
            };
            walk.Hold(MadeUpWalk.FORWARD).Go(0.2f);
            Assert.That(walk.Speed, Is.EqualTo(240f).Within(3f), "He has come up to speed before it.");
            walk.GoUntil(() => walk.Speed < 200f);
            Assert.That(walk.Speed, Is.EqualTo(kept).Within(20f));
        }

        [TestCase(20f)]
        [TestCase(35f)]
        public void AWallHoldsHimNoMoreWhereTheGroundRisesAlongIt(float angle)
        {
            float wall = -angle * MathF.PI / 180f;
            var along = new Vector2(MathF.Cos(wall), MathF.Sin(wall));
            Solid ramp = MadeUpSolids.Ramp(new Vector3(200f, -4000f, 0f), new Vector3(2200f, 4000f, 1000f));
            var level = new MadeUpWalk(MadeUpSolids.Floor(0f), MadeUpSolids.Wall(-angle, 40f));
            var rising = new MadeUpWalk(MadeUpSolids.Floor(0f), MadeUpSolids.Wall(-angle, 40f), ramp);
            level.Hold(MadeUpWalk.FORWARD).Go(1.8f);
            rising.Hold(MadeUpWalk.FORWARD).Go(1.8f);
            float expected = level.Pace(0.5f);
            Assert.That(rising.Pace(0.5f), Is.EqualTo(expected).Within(12f));
            Assert.That(rising.Leader.Place.Z, Is.GreaterThan(30f));
            Assert.That(rising.IsOnGround, Is.True);
            Assert.That(along.X * rising.Leader.Velocity.X + along.Y * rising.Leader.Velocity.Y, Is.GreaterThan(0f));
        }

        [Test]
        public void HeStopsBeforeAWallAndGoesOnBesideIt()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f), MadeUpSolids.Wall(0f, 100f));
            walk.Yaw = 90f;
            walk.Hold(MadeUpWalk.FORWARD).Go(2f);
            Assert.That(walk.Leader.Place.Y, Is.EqualTo(100f - MadeUpWalk.HALF_WIDTH).Within(0.2f));
            Assert.That(walk.Pace(0.2f), Is.LessThan(1f));

            walk.Yaw = 0f;
            walk.Go(0.5f);
            Assert.That(walk.Pace(), Is.EqualTo(240f).Within(5f), "The wall does not hold him when he goes along it.");
        }

        [Test]
        public void HeComesAwayFromAWallAsFromOpenGround()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f), MadeUpSolids.Wall(0f, 100f));
            walk.Yaw = 90f;
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            walk.Hold(MadeUpWalk.BACK);
            Assert.That(walk.GoUntil(() => walk.Speed > 228f), Is.EqualTo(0.15f).Within(0.035f));
        }

        [TestCase(38f)]
        [TestCase(45f)]
        [TestCase(52f)]
        public void HeStandsStillInACorner(float yaw)
        {
            var walk = new MadeUpWalk(
                MadeUpSolids.Floor(0f), MadeUpSolids.Wall(0f, 100f),
                MadeUpSolids.Block(new Vector3(100f, -4000f, 0f), new Vector3(200f, 4000f, 200f)));
            walk.Yaw = yaw;
            walk.Hold(MadeUpWalk.FORWARD).Go(4f);
            Vector3 corner = walk.Leader.Place;
            Assert.That(corner.X, Is.EqualTo(100f - MadeUpWalk.HALF_WIDTH).Within(0.3f));
            Assert.That(corner.Y, Is.EqualTo(100f - MadeUpWalk.HALF_WIDTH).Within(0.3f));
            for (int frame = 0; frame < 60; frame++)
            {
                Assert.That(Vector3.Distance(walk.Frame().Leader.Place, corner), Is.LessThan(0.2f), "He trembles.");
            }
        }

        [Test]
        public void HeGetsThroughAGapThatIsWiderThanHe()
        {
            var walk = new MadeUpWalk(
                MadeUpSolids.Floor(0f),
                MadeUpSolids.Block(new Vector3(100f, -500f, 0f), new Vector3(116f, -12.5f, 200f)),
                MadeUpSolids.Block(new Vector3(100f, 12.5f, 0f), new Vector3(116f, 500f, 200f)));
            walk.Hold(MadeUpWalk.FORWARD).Go(1.5f);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(200f));
        }

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.PlayerFence, true)]
        [TestCase(Matter.CharacterFence, false)]
        [TestCase(Matter.Water, false)]
        [TestCase(Matter.Mist, false)]
        public void WhatStopsHim(Matter matter, bool isStopped)
        {
            Solid wall = MadeUpSolids.Block(new Vector3(100f, -500f, 0f), new Vector3(116f, 500f, 200f), matter);
            var inMap = new MadeUpWalk(MadeUpSolids.Floor(0f), wall);
            var ofEntity = new MadeUpWalk(MadeUpSolids.Floor(0f));
            ofEntity.AddBody(Vector3.Zero, wall);
            foreach (MadeUpWalk walk in new[] { inMap, ofEntity })
            {
                walk.Hold(MadeUpWalk.FORWARD).Go(1.5f);
                Assert.That(walk.Leader.Place.X < 100f, Is.EqualTo(isStopped));
            }
        }

        [Test]
        public void SomebodyStopsHim()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            Entity somebody = walk.AddSomebody(new Vector3(100f, 0f, 0f));
            walk.Hold(MadeUpWalk.FORWARD).Go(1.5f);
            Assert.That(walk.Leader.Place.X, Is.EqualTo(100f - 16f - MadeUpWalk.HALF_WIDTH).Within(0.2f));

            somebody.Stops = Stops.Nothing;
            walk.Go(1f);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(100f));
        }

        // Runs or walks along a long wall that stands across his way by that angle.
        private static void AssertPaces(float angle, float least, float most, params string[] held)
        {
            foreach (int rate in RATES)
            {
                var walk = new MadeUpWalk(MadeUpSolids.Floor(0f), MadeUpSolids.Wall(-angle, 40f))
                {
                    FramesPerSecond = rate,
                };
                walk.Hold(held).Go(2f);
                Assert.That(walk.Leader.Velocity.X, Is.GreaterThanOrEqualTo(0f));
                Assert.That(walk.Pace(), Is.InRange(least, most), $"{rate} frames a second, at {angle}");
            }
        }
    }
}
