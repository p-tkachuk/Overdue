using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Stairs, slopes, edges and what else he stands on or cannot get through.</summary>
    [TestFixture]
    internal sealed class WalkGroundTests
    {
        private const float WIDE = 400f;

        // He comes along X from 0, and his corner is far behind what is built from 200 on.
        private static Street Along(bool hasFloor = true)
        {
            var street = new Street(hasFloor);
            street.AddCorner("far", new Vector3(900f, 0f, 0f), "target", "home");
            street.AddCorner("home", Vector3.Zero, "target", "far");
            return street;
        }

        private static void Build(Street street, float from, float to, float low, float high) =>
            street.Build(new Vector3(from, -WIDE, low), new Vector3(to, WIDE, high));

        // How far he comes before he is stuck, which is not yet after so few ticks.
        private static Vector3 Farthest(Street street, Entity who)
        {
            List<Vector3> places = street.Watch(who, 34);
            return places[places.Count - 1];
        }

        [TestCase(18f, true)]
        [TestCase(20f, false)]
        public void HeClimbsAStep(float height, bool climbs)
        {
            Street street = Along();
            Build(street, 200f, 600f, 0f, height);
            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero));
            Assert.That(end.X, climbs ? Is.GreaterThan(250f) : Is.InRange(140f, 184.1f));
            Assert.That(end.Z, Is.EqualTo(Street.OVER + (climbs ? height : 0f)).Within(0.01f));
        }

        [Test]
        public void HeClimbsStairs()
        {
            Street street = Along();
            for (int step = 0; step < 8; step++)
            {
                Build(street, 100f + 24f * step, 800f, 0f, 12f * (step + 1));
            }

            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero, 12f));
            Assert.That(end.Z, Is.EqualTo(96f + Street.OVER).Within(0.01f));
        }

        [TestCase(18f)]
        [TestCase(34f)]
        public void HeGoesDownAStep(float depth)
        {
            Street street = Along(false);
            Build(street, -200f, 200f, -200f, 0f);
            Build(street, 200f, 1000f, -200f, -depth);
            Entity who = street.AddWalker("far", Vector3.Zero);
            List<Vector3> places = street.Watch(who, 34);
            Assert.That(places.Last().X, Is.GreaterThan(240f));
            Assert.That(places.Last().Z, Is.EqualTo(Street.OVER - depth).Within(0.01f));
            for (int tick = 1; tick < places.Count; tick++)
            {
                Assert.That(places[tick - 1].Z - places[tick].Z, Is.LessThan(18.1f), $"tick {tick}");
            }
        }

        [Test]
        public void HeDoesNotFallDownADeepEdge()
        {
            Street street = Along(false);
            Build(street, -200f, 200f, -200f, 0f);
            Build(street, 200f, 1000f, -200f, -40f);
            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero));
            Assert.That(end.X, Is.InRange(140f, 184.1f), "All of his box has to have ground.");
            Assert.That(end.Z, Is.EqualTo(Street.OVER).Within(0.01f));
        }

        [Test]
        public void HeCrossesAGapThatIsNotDeep()
        {
            Street street = Along(false);
            Build(street, -200f, 200f, -200f, 0f);
            Build(street, 200f, 230f, -200f, -30f);
            Build(street, 230f, 1000f, -200f, 0f);
            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero));
            Assert.That(end.X, Is.GreaterThan(240f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HeGoesUpAndDownASlope(bool up)
        {
            Street street = Along();
            street.Build(MadeUpSolids.Ramp(new Vector3(200f, -WIDE, 0f), new Vector3(350f, WIDE, 100f)));
            Build(street, 350f, 900f, 0f, 100f);
            Entity who = up
                ? street.AddWalker("far", new Vector3(120f, 0f, 0f))
                : street.AddWalker("home", new Vector3(480f, 0f, 100f));
            List<Vector3> places = street.Watch(who, 45);
            Assert.That(places.Last().X, up ? Is.GreaterThan(400f) : Is.LessThan(180f));
            Assert.That(places.Last().Z, Is.EqualTo(Street.OVER + (up ? 100f : 0f)).Within(0.01f));
            Assert.That(places.Zip(places.Skip(1), Street.Between).Skip(3), Is.All.EqualTo(8f).Within(0.1f),
                "As fast as on the flat, over the ground.");
        }

        [TestCase(66f, true)]
        [TestCase(60f, false)]
        public void HeGoesUnderACeilingAsLowAsHeIsHigh(float height, bool passes)
        {
            Street street = Along();
            Build(street, 200f, 600f, height, 200f);
            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero));
            Assert.That(end.X, passes ? Is.GreaterThan(250f) : Is.InRange(140f, 184.1f));
        }

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.PlayerFence, true)]
        [TestCase(Matter.CharacterFence, true)]
        [TestCase(Matter.Water, false)]
        [TestCase(Matter.Mist, false)]
        public void WhatIsInTheWayMatters(Matter matter, bool stops)
        {
            Street street = Along();
            street.Build(new Vector3(200f, -WIDE, 0f), new Vector3(216f, WIDE, 200f), matter);
            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero));
            Assert.That(end.X, stops ? Is.LessThan(184.1f) : Is.GreaterThan(240f));
        }

        [TestCase(Matter.PlayerFence, true)]
        [TestCase(Matter.CharacterFence, true)]
        [TestCase(Matter.Solid, false)]
        public void SomeAreSentThroughFences(Matter matter, bool passes)
        {
            Street street = Along();
            street.Build(new Vector3(200f, -WIDE, 0f), new Vector3(216f, WIDE, 200f), matter);
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            who.Walk.PassesFences = true;
            street.Pass(34);
            Assert.That(who.Place.X, passes ? Is.GreaterThan(240f) : Is.LessThan(184.1f));
        }

        [Test]
        public void ABodyStopsHimWhereItIsNow()
        {
            Street street = Along();
            Entity gate = street.AddBody("func_wall", new Vector3(0f, -WIDE, 0f), new Vector3(16f, WIDE, 100f));
            gate.PutAt(new Vector3(200f, 0f, 0f), Vector3.Zero);
            Vector3 end = Farthest(street, street.AddWalker("far", Vector3.Zero));
            Assert.That(end.X, Is.LessThan(184.1f));
        }

        [Test]
        public void HeGoesOnFromWhereALiftHasTakenHim()
        {
            Street street = Along(false);
            Entity lift = street.AddBody("func_train", new Vector3(-100f, -100f, -10f), new Vector3(100f, 100f, 0f));
            Build(street, 100f, 1000f, 0f, 90f);
            Entity who = street.AddWalker("far", new Vector3(-80f, 0f, 0f));
            street.Enter();
            var up = new Vector3(0f, 0f, 9f);
            for (int tick = 0; tick < 10; tick++)
            {
                street.Level.Ticks++;
                lift.MoveTo(lift.Place + up, Vector3.Zero);
                who.MoveTo(who.Place + up, who.Angles);
                street.Run.Tick(who);
                Assert.That(who.Place.Z, Is.EqualTo(lift.Place.Z + Street.OVER).Within(0.01f));
            }

            street.Pass(20);
            Assert.That(who.Place.X, Is.GreaterThan(120f));
            Assert.That(who.Place.Z, Is.EqualTo(90f + Street.OVER).Within(0.01f));
        }

        [Test]
        public void HeTouchesTheZonesThatHeComesTo()
        {
            Street street = Along();
            Entity zone = street.AddZone(new Vector3(200f, -50f, 0f), new Vector3(250f, 50f, 50f));
            Entity beside = street.AddZone(new Vector3(200f, 60f, 0f), new Vector3(250f, 90f, 50f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            int before = street.Until(() => street.Movers.Touched.Any(touch => touch.What == zone));
            Assert.That(who.Place.X, Is.InRange(200f - Street.HALF_WIDTH - 2.1f, 200f - Street.HALF_WIDTH + 6f));
            Assert.That(before, Is.GreaterThan(5));
            street.Pass(3);
            Assert.That(street.Movers.Touched.Count(touch => touch.What == zone), Is.EqualTo(4), "In each tick.");
            Assert.That(street.Movers.Touched.All(touch => touch.Who == who), Is.True);
            street.Pass(20);
            Assert.That(street.Movers.Touched.Any(touch => touch.What == beside), Is.False);
        }

        [TestCase(17f, true)]
        [TestCase(20f, false)]
        public void AZoneTwoUnitsBesideHimIsTouched(float beside, bool touches)
        {
            Street street = Along();
            Entity zone = street.AddZone(new Vector3(100f, beside, 0f), new Vector3(150f, 90f, 50f));
            street.AddWalker("far", Vector3.Zero);
            street.Pass(30);
            Assert.That(street.Movers.Touched.Any(touch => touch.What == zone), Is.EqualTo(touches));
        }

        [Test]
        public void TheLeaderTouchesNothingByThisPart()
        {
            Street street = Along();
            street.AddZone(new Vector3(100f, -50f, 0f), new Vector3(150f, 50f, 50f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Level.Leader = who;
            street.HaveLeader();
            street.Pass(30);
            Assert.That(who.Place.X, Is.GreaterThan(200f));
            Assert.That(street.Movers.Touched, Is.Empty);
        }

        [Test]
        public void WhoStandsTouchesNothing()
        {
            Street street = Along();
            street.AddZone(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 50f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            who.Walk.IsKept = true;
            street.Pass(5);
            Assert.That(street.Movers.Touched, Is.Empty);
        }
    }
}
