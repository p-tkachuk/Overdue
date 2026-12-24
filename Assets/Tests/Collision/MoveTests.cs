using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Maps;
using static Overdue.Tests.MadeUpPlace;
using static Overdue.Tests.MadeUpSolids;

namespace Overdue.Tests
{
    /// <summary>How far a move gets in the map itself, and what stops it.</summary>
    public sealed class MoveTests
    {
        private static readonly Solid WALL = Block(new Vector3(100, -200, 0), new Vector3(116, 200, 200));

        [Test]
        public void AMoveThatMeetsNothingGoesAllTheWay()
        {
            var place = new MadeUpPlace(WALL);
            Vector3 to = new Vector3(-300.3f, 17.7f, 50.1f);

            Meeting meeting = place.Walk(new Vector3(0, 0, 10), to);

            AssertWentAllTheWay(meeting, to);
            Assert.That(meeting.Normal, Is.EqualTo(Vector3.Zero));
            Assert.That(meeting.Matter, Is.EqualTo(Matter.None));
            Assert.That(meeting.Picture, Is.Null);
            Assert.That(meeting.BeginsInside, Is.False);
            Assert.That(meeting.StaysInside, Is.False);
        }

        [Test]
        public void ABoxStopsAThirtySecondBeforeAWall()
        {
            var place = new MadeUpPlace(WALL);

            Meeting meeting = place.Walk(new Vector3(0, 0, 10), new Vector3(200, 0, 10));

            AssertNear(meeting.Place, new Vector3(84 - GAP, 0, 10));
            Assert.That(meeting.IsStopped, Is.True);
            Assert.That(meeting.Share, Is.EqualTo((84 - GAP) / 200).Within(0.0001f));
            Assert.That(meeting.Entity, Is.Null);
        }

        [Test]
        public void ItSaysWhichSideItMet()
        {
            const Matter WITHOUT_A_NAME = (Matter)(1 << 27);
            const Matter GLASS = Matter.Window | Matter.Mist | WITHOUT_A_NAME;
            var place = new MadeUpPlace(
                Block(new Vector3(100, -200, 0), new Vector3(116, 200, 200), GLASS, "textures/pane"));
            var obstacles = new Obstacles(Matter.Solid | Matter.Window, Matter.None);

            Meeting meeting = place.Look(new Vector3(200, 0, 50), new Vector3(0, 0, 50), obstacles);

            AssertNear(meeting.Normal, Vector3.UnitX);
            Assert.That(meeting.Distance, Is.EqualTo(116).Within(NEARLY));
            Assert.That(meeting.Matter, Is.EqualTo(GLASS));
            Assert.That(meeting.Picture, Is.EqualTo("textures/pane"));
        }

        [Test]
        public void AtAFlatAngleItStopsFartherBackAlongItsWay()
        {
            var place = new MadeUpPlace(WALL);

            Meeting meeting = place.Look(new Vector3(90, -150, 50), new Vector3(110, 150, 50));

            AssertNear(meeting.Place, new Vector3(100 - GAP, -150 + 15 * (10 - GAP), 50));
        }

        [Test]
        public void ALineStopsBeforeASlopeMeasuredSquareToIt()
        {
            var place = new MadeUpPlace(Ramp(new Vector3(0, -50, 0), new Vector3(100, 50, 100)));

            Meeting meeting = place.Look(new Vector3(40, 0, 200), new Vector3(40, 0, 0));

            AssertNear(meeting.Place, new Vector3(40, 0, 40 + GAP * MathF.Sqrt(2)));
            AssertNear(meeting.Normal, Vector3.Normalize(new Vector3(-1, 0, 1)));
            Assert.That(meeting.Picture, Is.EqualTo("textures/slope"));
        }

        [Test]
        public void ABoxStandsOnASlopeWithItsEdge()
        {
            var place = new MadeUpPlace(Ramp(new Vector3(0, -50, 0), new Vector3(100, 50, 100)));

            Meeting meeting = place.Walk(new Vector3(40, 0, 200), new Vector3(40, 0, 0));

            AssertNear(meeting.Place, new Vector3(40, 0, 56 + GAP * MathF.Sqrt(2)));
            AssertNear(meeting.Normal, Vector3.Normalize(new Vector3(-1, 0, 1)));
        }

        [Test]
        public void ABoxStandsOnTheTopEdgeOfARamp()
        {
            var place = new MadeUpPlace(Ramp(new Vector3(0, -50, 0), new Vector3(100, 50, 100)));

            Meeting meeting = place.Walk(new Vector3(95, 0, 200), new Vector3(95, 0, 0));

            AssertNear(meeting.Place, new Vector3(95, 0, 100 + GAP));
            AssertNear(meeting.Normal, Vector3.UnitZ);
            Assert.That(meeting.Picture, Is.Null);
        }

        [Test]
        public void TheBoxNeedNotHoldItsPlace()
        {
            var place = new MadeUpPlace(WALL);

            Meeting meeting = place.Space.Move(
                new Vector3(0, 0, 0), new Vector3(200, 0, 0), new Vector3(20, -12, 30), new Vector3(36, 12, 62), All);

            AssertNear(meeting.Place, new Vector3(64 - GAP, 0, 0));
        }

        [Test]
        public void AMoveThatWouldEndTooNearEndsEarly()
        {
            var place = new MadeUpPlace(WALL);

            Meeting meeting = place.Walk(new Vector3(80, 0, 10), new Vector3(83.99f, 0, 10));

            Assert.That(meeting.IsStopped, Is.True);
            Assert.That(meeting.Place.X, Is.EqualTo(84 - GAP).Within(0.002f));
        }

        [Test]
        public void WhoIsTooNearAlreadyGetsNoNearer()
        {
            var place = new MadeUpPlace(WALL);
            Vector3 near = new Vector3(83.99f, 0, 10);

            Meeting meeting = place.Walk(near, new Vector3(200, 40, 10));

            Assert.That(meeting.Share, Is.EqualTo(0f));
            Assert.That(meeting.Place, Is.EqualTo(near));
            AssertNear(meeting.Normal, -Vector3.UnitX);
            Assert.That(meeting.BeginsInside, Is.False);
        }

        [Test]
        public void WhoIsNearMayGoAwayOrAlong()
        {
            var place = new MadeUpPlace(WALL);
            Vector3 near = new Vector3(83.99f, 0, 10);
            Vector3 away = new Vector3(60, 5, 10);
            Vector3 along = new Vector3(83.99f, 90, 30);

            AssertWentAllTheWay(place.Walk(near, away), away);
            AssertWentAllTheWay(place.Walk(near, along), along);
        }

        [Test]
        public void SideOnSideIsMeeting()
        {
            // The box is as wide as the way beside the ledge, to the last bit.
            var place = new MadeUpPlace(Floor(0), Block(new Vector3(16, -50, 0), new Vector3(80, 50, 40)));

            Meeting meeting = place.Walk(new Vector3(0, 0, 100), new Vector3(0, 0, 10));

            AssertNear(meeting.Place, new Vector3(0, 0, 40 + GAP));
        }

        [TestCase(GAP, 0f)]
        [TestCase(0.01f, 0f)]
        [TestCase(GAP, 0.02f)]
        [TestCase(0.01f, 0.005f)]
        public void WhoSlidesOverASeamIsNotStopped(float above, float step)
        {
            var place = new MadeUpPlace(
                Block(new Vector3(-100, -100, -16), new Vector3(0, 100, 0)),
                Block(new Vector3(0, -100, -48), new Vector3(100, 100, step)));
            Vector3 to = new Vector3(60, 7, above);

            AssertWentAllTheWay(place.Walk(new Vector3(-60, 0, above), to), to);
        }

        [Test]
        public void TheFirstSolidInTheWayStopsIt()
        {
            Solid farther = Block(new Vector3(140, -200, 0), new Vector3(150, 200, 200), Matter.Solid, "textures/far");
            Solid nearer = Block(new Vector3(60, -200, 0), new Vector3(70, 200, 200), Matter.Solid, "textures/near");
            var place = new MadeUpPlace(farther, WALL, nearer);

            Meeting there = place.Look(new Vector3(0, 0, 50), new Vector3(300, 0, 50));
            Meeting back = place.Look(new Vector3(300, 0, 50), new Vector3(0, 0, 50));

            Assert.That(there.Picture, Is.EqualTo("textures/near"));
            Assert.That(back.Picture, Is.EqualTo("textures/far"));
        }

        [Test]
        public void WhatIsNotAskedForIsNotThere()
        {
            var place = new MadeUpPlace(
                Block(new Vector3(50, -200, 0), new Vector3(60, 200, 200), Matter.CharacterFence),
                Block(new Vector3(70, -200, 0), new Vector3(80, 200, 200), Matter.Water | Matter.Mist),
                WALL);

            Meeting anybody = place.Look(
                new Vector3(0, 0, 50), new Vector3(300, 0, 50), Stopping(Matter.Solid | Matter.CharacterFence));
            Meeting player = place.Look(
                new Vector3(0, 0, 50), new Vector3(300, 0, 50), Stopping(Matter.Solid | Matter.PlayerFence));
            Meeting inside = place.Look(new Vector3(55, 0, 50), new Vector3(75, 0, 50));

            AssertNear(anybody.Place, new Vector3(50 - GAP, 0, 50));
            AssertNear(player.Place, new Vector3(100 - GAP, 0, 50));
            Assert.That(inside.BeginsInside, Is.False);
        }

        [Test]
        public void AFarWayIsAsExactAsAShortOne()
        {
            var place = new MadeUpPlace(Block(new Vector3(4000, -4096, -4096), new Vector3(4096, 4096, 4096)));

            Meeting meeting = place.Walk(new Vector3(-4000, 100, -3500), new Vector3(4090, 100, -3500));

            Assert.That(meeting.Place.X, Is.EqualTo(3984 - GAP).Within(NEARLY));
        }

        [Test]
        public void ManySlidesNeverEndInTheFloor()
        {
            var place = new MadeUpPlace(Ramp(new Vector3(-900, -900, -300), new Vector3(900, 900, 233)));
            Meeting standing = place.Walk(new Vector3(0.1f, 0.2f, 300), new Vector3(0.1f, 0.2f, -300));
            Vector3 normal = standing.Normal;
            Vector3 at = standing.Place;
            for (int step = 0; step < 4000; step++)
            {
                double heading = step * 0.37;
                Vector3 way = new Vector3((float)Math.Cos(heading), (float)Math.Sin(heading), 0) * 9.3f;
                Meeting slide = place.Walk(at, at + way - normal * Vector3.Dot(way, normal));
                Assert.That(slide.BeginsInside, Is.False, $"in the slope after {step} steps");
                at = slide.Place;
            }

            float height = Vector3.Dot(normal, at) - 16 * Math.Abs(normal.X) - standing.Distance;
            Assert.That(height, Is.GreaterThan(GAP - 0.003f));
        }

        [Test]
        public void NobodyGetsNearerBitByBit()
        {
            var place = new MadeUpPlace(Floor(0));
            Vector3 at = new Vector3(0, 0, GAP);
            for (int step = 0; step < 100; step++)
            {
                at = place.Walk(at, at - new Vector3(0, 0, 0.0009f)).Place;
            }

            Assert.That(at.Z, Is.GreaterThan(GAP - 0.003f));
        }

        /// <summary>Farther than 1,000 units from the middle, whoever slides aims a hair away from the side.</summary>
        [TestCase(900f, 0f)]
        [TestCase(3900f, 0.001f)]
        public void RoundingStopsNoSlideOfAHundredMoves(float x, float hair)
        {
            var place = new MadeUpPlace(Ramp(new Vector3(x - 900, -900, -300), new Vector3(x + 190, 900, 23)));
            Meeting standing = place.Walk(new Vector3(x, 300, 300), new Vector3(x, 300, -300));
            Vector3 normal = standing.Normal;
            Vector3 at = standing.Place;
            for (int step = 0; step < 100; step++)
            {
                double heading = step * 0.37;
                Vector3 way = new Vector3((float)Math.Cos(heading), (float)Math.Sin(heading), 0) * 9.3f;
                Vector3 to = at + way - normal * (Vector3.Dot(way, normal) - hair);
                AssertWentAllTheWay(place.Walk(at, to), to);
                at = to;
            }
        }

        [Test]
        public void SomebodyClimbsAStair()
        {
            var place = new MadeUpPlace(Floor(0), Block(new Vector3(50, -100, 0), new Vector3(200, 100, 16)));
            Meeting ahead = place.Walk(new Vector3(20, 0, GAP), new Vector3(60, 0, GAP));

            Meeting up = place.Walk(ahead.Place, ahead.Place + new Vector3(0, 0, 18));
            Meeting over = place.Walk(up.Place, up.Place + new Vector3(26, 0, 0));
            Meeting down = place.Walk(over.Place, over.Place - new Vector3(0, 0, 36));

            AssertNear(ahead.Place, new Vector3(34 - GAP, 0, GAP));
            AssertNear(down.Place, new Vector3(60 - GAP, 0, 16 + GAP));
            AssertNear(down.Normal, Vector3.UnitZ);
        }
    }
}
