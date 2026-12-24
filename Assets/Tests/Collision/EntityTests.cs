using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using static Overdue.Tests.MadeUpPlace;
using static Overdue.Tests.MadeUpSolids;

namespace Overdue.Tests
{
    /// <summary>Who among the entities stops a move.</summary>
    public sealed class EntityTests
    {
        private static readonly Vector3 FROM = new Vector3(0, 0, 30);
        private static readonly Vector3 TO = new Vector3(300, 0, 30);
        private static readonly Solid DOOR = Block(
            new Vector3(100, -40, 0), new Vector3(110, 40, 90), Matter.Solid | Matter.Mist, "textures/door");

        [Test]
        public void SomebodysBoxStopsIt()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity other = place.AddSomebody(new Vector3(100, 0, 0));

            Meeting meeting = place.Walk(FROM, TO);

            AssertNear(meeting.Place, new Vector3(68 - GAP, 0, 30));
            Assert.That(meeting.Entity, Is.SameAs(other));
            Assert.That(meeting.Matter, Is.EqualTo(Matter.Somebody));
            Assert.That(meeting.Picture, Is.Null);
            AssertNear(meeting.Normal, -Vector3.UnitX);
            Assert.That(meeting.Distance, Is.EqualTo(-84).Within(NEARLY));
        }

        [Test]
        public void ABoxNeverTurns()
        {
            var place = new MadeUpPlace(Floor(0));
            place.AddSomebody(new Vector3(100, 0, 0)).PutAt(new Vector3(100, 0, 0), new Vector3(10, 45, 90));

            AssertNear(place.Look(FROM, TO).Place, new Vector3(84 - GAP, 0, 30));
        }

        [Test]
        public void ABodyStandsAtItsPlace()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity door = place.AddBody(new Vector3(50, 10, 5), Vector3.Zero, DOOR);

            Meeting meeting = place.Look(FROM, TO);

            AssertNear(meeting.Place, new Vector3(150 - GAP, 0, 30));
            Assert.That(meeting.Entity, Is.SameAs(door));
            Assert.That(meeting.Distance, Is.EqualTo(-150).Within(NEARLY));
            Assert.That(meeting.Matter, Is.EqualTo(Matter.Solid | Matter.Mist));
            Assert.That(meeting.Picture, Is.EqualTo("textures/door"));
        }

        [Test]
        public void TheBoxOfABodyDoesNotStopIt()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity door = place.AddBody(Vector3.Zero, Vector3.Zero, DOOR);
            door.Lowest = new Vector3(-10);
            door.Highest = new Vector3(10);

            AssertNear(place.Look(FROM, TO).Place, new Vector3(100 - GAP, 0, 30));
        }

        [TestCase(Stops.Nothing)]
        [TestCase(Stops.Zone)]
        public void OthersDoNotStopIt(Stops stops)
        {
            var place = new MadeUpPlace(Floor(0));
            place.AddSomebody(new Vector3(100, 0, 0)).Stops = stops;
            place.AddBody(Vector3.Zero, Vector3.Zero, DOOR).Stops = stops;

            Meeting meeting = place.Look(FROM, TO);

            AssertWentAllTheWay(meeting, TO);
        }

        [TestCase(0)]
        [TestCase(77)]
        public void ABodyThatTheMapDoesNotHaveStopsNobody(int body)
        {
            var place = new MadeUpPlace(DOOR);
            place.AddBody(new Vector3(-60, 0, 0), Vector3.Zero, DOOR).Look.Body = body;

            Assert.That(place.Look(FROM, TO).Entity, Is.Null);
        }

        [Test]
        public void EachMoveSaysWhatStopsIt()
        {
            var place = new MadeUpPlace(Floor(0), Block(new Vector3(200, -40, 0), new Vector3(210, 40, 90)));
            Entity other = place.AddSomebody(new Vector3(50, 0, 0));
            Entity door = place.AddBody(Vector3.Zero, Vector3.Zero, DOOR);
            Entity fence = place.AddBody(new Vector3(-20, 0, 0), Vector3.Zero, Block(
                new Vector3(100, -40, 0), new Vector3(110, 40, 90), Matter.PlayerFence));

            Entity Met(Obstacles obstacles) => place.Look(FROM, TO, obstacles).Entity;

            Assert.That(Met(new Obstacles(Matter.Solid, Matter.Solid | Matter.Somebody)), Is.SameAs(other));
            Assert.That(Met(new Obstacles(Matter.Solid, Matter.Solid | Matter.Somebody, other)), Is.SameAs(door));
            Assert.That(Met(new Obstacles(Matter.Solid, Matter.Solid)), Is.SameAs(door));
            Assert.That(Met(new Obstacles(Matter.Solid, Matter.Solid | Matter.PlayerFence)), Is.SameAs(fence));
            Assert.That(Met(new Obstacles(Matter.Solid | Matter.PlayerFence, Matter.Somebody, other)), Is.Null);
        }

        [Test]
        public void WhoPassesIsNotThere()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity near = place.AddSomebody(new Vector3(50, 0, 0));
            Entity door = place.AddBody(Vector3.Zero, Vector3.Zero, DOOR);
            Entity far = place.AddSomebody(new Vector3(150, 0, 0));
            var obstacles = new Obstacles(
                Matter.Solid, Matter.Solid | Matter.Somebody, null, entity => entity == near || entity == door);

            Meeting meeting = place.Look(FROM, TO, obstacles);
            Meeting inside = place.Look(new Vector3(50, 0, 30), TO, obstacles);

            Assert.That(meeting.Entity, Is.SameAs(far));
            Assert.That(inside.BeginsInside, Is.False);
            Assert.That(
                place.Look(FROM, TO, new Obstacles(Matter.Solid, Matter.Solid, null, entity => entity == near)).Entity,
                Is.SameAs(door));
        }

        [Test]
        public void OfThoseAsNearTheMapComesFirstAndThenTheLowerNumber()
        {
            var place = new MadeUpPlace(Floor(0), Block(new Vector3(200, -400, 0), new Vector3(210, 400, 90)));
            place.AddSomebody(new Vector3(216, 0, 0));
            Entity first = place.AddSomebody(new Vector3(100, 200, 0));
            place.AddSomebody(new Vector3(100, 210, 0));

            Meeting atWall = place.Look(FROM, TO);
            Meeting atOthers = place.Look(FROM + new Vector3(0, 205, 0), TO + new Vector3(0, 205, 0));

            Assert.That(atWall.IsStopped, Is.True);
            Assert.That(atWall.Entity, Is.Null);
            Assert.That(atOthers.Entity, Is.SameAs(first));
        }

        [Test]
        public void WhatChangesInTheLevelCountsAtTheNextQuestion()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity door = place.AddBody(Vector3.Zero, Vector3.Zero, DOOR);
            AssertNear(place.Look(FROM, TO).Place, new Vector3(100 - GAP, 0, 30));

            door.MoveTo(new Vector3(40, 0, 0), Vector3.Zero);
            AssertNear(place.Look(FROM, TO).Place, new Vector3(140 - GAP, 0, 30));

            // Seen from above, X goes to Y.
            door.MoveTo(new Vector3(140, -105, 0), new Vector3(0, 90, 0));
            AssertNear(place.Look(FROM, TO).Place, new Vector3(100 - GAP, 0, 30));

            Entity other = place.AddSomebody(new Vector3(50, 0, 0));
            Assert.That(place.Look(FROM, TO).Entity, Is.SameAs(other));

            other.Highest = new Vector3(16, 16, 20);
            Assert.That(place.Look(FROM, TO).Entity, Is.SameAs(door));

            door.Stops = Stops.Nothing;
            Assert.That(place.Look(FROM, TO).IsStopped, Is.False);

            other.Highest = new Vector3(16, 16, 64);
            place.Level.Remove(other);
            door.Stops = Stops.Body;
            Assert.That(place.Look(FROM, TO).Entity, Is.SameAs(door));
        }

        [TestCase(-0.005f, false)]
        [TestCase(0.005f, false)]
        [TestCase(-0.05f, true)]
        public void AsNearAsAHundredthTheMapIsNamedFirst(float behind, bool isSomebodyNamed)
        {
            var place = new MadeUpPlace(Block(new Vector3(200, -400, 0), new Vector3(210, 400, 90)));
            Entity somebody = place.AddSomebody(new Vector3(216 + behind, 0, 0));

            Meeting meeting = place.Look(FROM, TO);

            Assert.That(meeting.Entity, Is.SameAs(isSomebodyNamed ? somebody : null));
            // Whoever is named, it ends at the nearest.
            Assert.That(meeting.Place.X, Is.EqualTo(200 + Math.Min(behind, 0) - GAP).Within(0.002f));
        }

        [Test]
        public void ABodyAndABoxCountByTheirNumbersAlike()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity door = place.AddBody(
                Vector3.Zero, Vector3.Zero, Block(new Vector3(84, -40, 0), new Vector3(110, 40, 90)));
            place.AddSomebody(new Vector3(100, 0, 0));

            Assert.That(place.Look(FROM, TO).Entity, Is.SameAs(door));
            Assert.That(place.Look(new Vector3(100, 0, 30), TO).BeginsIn, Is.SameAs(door));
        }

        [Test]
        public void ADoorThatTurnsWhereItStandsIsMetWhereItIsNow()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity door = place.AddBody(
                Vector3.Zero, Vector3.Zero, Block(new Vector3(0, -2, 0), new Vector3(48, 2, 90)));
            Vector3 beyond = new Vector3(40, 100, 5);
            AssertNear(place.Look(new Vector3(40, -100, 5), beyond).Place, new Vector3(40, -2 - GAP, 5));

            door.MoveTo(Vector3.Zero, new Vector3(0, 90, 0));

            AssertWentAllTheWay(place.Look(new Vector3(40, -100, 5), beyond), beyond);
            AssertNear(
                place.Look(new Vector3(100, 40, 5), new Vector3(-100, 40, 5)).Place, new Vector3(2 + GAP, 40, 5));
        }

        [Test]
        public void ALiftCarriesWhoStandsOnIt()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity lift = place.AddBody(
                Vector3.Zero, Vector3.Zero, Block(new Vector3(-50, -50, 0), new Vector3(50, 50, 8)));
            float standing = 8 + GAP;
            for (int tick = 1; tick <= 200; tick++)
            {
                Vector3 up = new Vector3(0, 0, tick * 3.7f);
                lift.MoveTo(up, Vector3.Zero);
                Meeting ground = place.Walk(
                    up + new Vector3(0, 0, standing + 2), up + new Vector3(0, 0, standing - 20));

                Assert.That(ground.Entity, Is.SameAs(lift));
                AssertNear(ground.Place, up + new Vector3(0, 0, standing));
            }
        }
    }
}
