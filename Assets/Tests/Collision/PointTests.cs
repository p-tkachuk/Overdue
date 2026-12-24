using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using static Overdue.Tests.MadeUpSolids;

namespace Overdue.Tests
{
    /// <summary>What a point is in, and who is touched by a box.</summary>
    public sealed class PointTests
    {
        private static readonly Vector3 HALF = new Vector3(5);

        [Test]
        public void APointIsInAllThatHasIt()
        {
            const Matter POOL = Matter.Water | Matter.Mist;
            var place = new MadeUpPlace(
                Block(new Vector3(-100, -100, 0), new Vector3(100, 100, 50), POOL),
                Block(new Vector3(-100, -100, 20), new Vector3(100, 100, 80), Matter.PlayerFence),
                Floor(0));

            Assert.That(place.Space.At(new Vector3(0, 0, -5)), Is.EqualTo(Matter.Solid));
            Assert.That(place.Space.At(new Vector3(0, 0, 10)), Is.EqualTo(POOL));
            Assert.That(place.Space.At(new Vector3(0, 0, 30)), Is.EqualTo(POOL | Matter.PlayerFence));
            Assert.That(place.Space.At(new Vector3(0, 0, 60)), Is.EqualTo(Matter.PlayerFence));
            Assert.That(place.Space.At(new Vector3(0, 0, 90)), Is.EqualTo(Matter.None));
            Assert.That(place.Space.At(new Vector3(5000, 5000, 5000)), Is.EqualTo(Matter.None));
        }

        [Test]
        public void APointUnderASlopeIsInItAndOneAboveIsNot()
        {
            var place = new MadeUpPlace(Ramp(Vector3.Zero, new Vector3(100, 50, 100)));

            Assert.That(place.Space.At(new Vector3(70, 25, 60)), Is.EqualTo(Matter.Solid));
            Assert.That(place.Space.At(new Vector3(60, 25, 70)), Is.EqualTo(Matter.None));
        }

        [Test]
        public void EntitiesThatStopCountToo()
        {
            var place = new MadeUpPlace(Floor(0));
            place.AddSomebody(new Vector3(0, 0, 1));
            Entity pool = place.AddBody(
                new Vector3(0, 0, 40), new Vector3(0, 0, 90),
                Block(new Vector3(-20, 0, -20), new Vector3(20, 60, 20), Matter.Water));
            place.AddBody(new Vector3(200, 0, 1), Vector3.Zero, Block(-HALF * 4, HALF * 4)).Stops = Stops.Zone;

            // The pool stands on end: its Y goes up.
            Assert.That(place.Space.At(new Vector3(0, 0, 30)), Is.EqualTo(Matter.Somebody));
            Assert.That(place.Space.At(new Vector3(0, 0, 50)), Is.EqualTo(Matter.Somebody | Matter.Water));
            Assert.That(place.Space.At(new Vector3(0, 0, 95)), Is.EqualTo(Matter.Water));
            Assert.That(place.Space.At(new Vector3(200, 0, 10)), Is.EqualTo(Matter.None));

            pool.Stops = Stops.Nothing;
            Assert.That(place.Space.At(new Vector3(0, 0, 95)), Is.EqualTo(Matter.None));
        }

        [Test]
        public void APointIsInADoorThatStandsOpen()
        {
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(Vector3.Zero, new Vector3(0, 30, 0), Block(new Vector3(0, -2, 0), new Vector3(48, 2, 90)));

            // 40 along the door, and as far to the other side of X.
            var within = new Vector3(34.641f, 20, 5);
            Assert.That(place.Space.At(within), Is.EqualTo(Matter.Solid));
            Assert.That(place.Space.At(within * new Vector3(1, -1, 1)), Is.EqualTo(Matter.None));
        }

        [Test]
        public void ThoseOfTheKindAreFoundInTheOrderOfTheirNumbers()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity[] zones = { AddZone(place, 30), AddZone(place, 900), AddZone(place, -30), AddZone(place, 0) };
            Entity body = place.AddBody(Vector3.Zero, Vector3.Zero, Block(-HALF, HALF));
            Entity box = place.AddSomebody(Vector3.Zero);
            place.AddSomebody(Vector3.Zero).Stops = Stops.Nothing;
            var found = new List<Entity> { box, body };

            place.Space.FindTouched(new Vector3(-40, -5, 0), new Vector3(40, 5, 10), Stops.Zone, found);
            Assert.That(found, Is.EqualTo(new[] { zones[0], zones[2], zones[3] }));

            Assert.That(Find(place, Vector3.Zero, Stops.Body), Is.EqualTo(new[] { body }));
            Assert.That(Find(place, Vector3.Zero, Stops.Box), Is.EqualTo(new[] { box }));
            Assert.That(Find(place, Vector3.Zero, Stops.Nothing), Is.Empty);
        }

        [Test]
        public void TouchingItsBoxIsEnough()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity zone = AddZone(place, 100);

            Assert.That(Find(place, new Vector3(90, 0, 0), Stops.Zone), Is.EqualTo(new[] { zone }));
            Assert.That(Find(place, new Vector3(89.9f, 0, 0), Stops.Zone), Is.Empty);
            Assert.That(Find(place, new Vector3(100, 10, 0), Stops.Zone), Is.EqualTo(new[] { zone }));
            Assert.That(Find(place, new Vector3(100, 0, -10.1f), Stops.Zone), Is.Empty);
        }

        [Test]
        public void ItsBoxDoesNotTurn()
        {
            var place = new MadeUpPlace(Floor(-900));
            Entity door = place.AddBody(
                new Vector3(100, 0, 0), new Vector3(0, 90, 0),
                Block(new Vector3(-70, 0, 0), new Vector3(0, 4, 20)));

            // Where its box is, and where the door itself stands.
            Assert.That(Find(place, new Vector3(50, 0, 0), Stops.Body), Is.EqualTo(new[] { door }));
            Assert.That(Find(place, new Vector3(100, -50, 0), Stops.Body), Is.Empty);
        }

        [Test]
        public void AZoneThatGrowsOrIsAddedIsFound()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity zone = AddZone(place, 0);
            Assert.That(Find(place, new Vector3(100, 0, 0), Stops.Zone), Is.Empty);

            zone.Highest = new Vector3(200, 5, 5);
            Assert.That(Find(place, new Vector3(100, 0, 0), Stops.Zone), Is.EqualTo(new[] { zone }));

            Entity later = AddZone(place, 100);
            Assert.That(Find(place, new Vector3(100, 0, 0), Stops.Zone), Is.EqualTo(new[] { zone, later }));
        }

        [Test]
        public void WhatIsMovedOrRemovedIsNoLongerTouched()
        {
            var place = new MadeUpPlace(Floor(0));
            Entity zone = AddZone(place, 0);
            Assert.That(Find(place, Vector3.Zero, Stops.Zone), Has.Count.EqualTo(1));

            zone.MoveTo(new Vector3(500, 0, 0), Vector3.Zero);
            Assert.That(Find(place, Vector3.Zero, Stops.Zone), Is.Empty);
            Assert.That(Find(place, new Vector3(500, 0, 0), Stops.Zone).Single(), Is.SameAs(zone));

            place.Level.Remove(zone);
            Assert.That(Find(place, new Vector3(500, 0, 0), Stops.Zone), Is.Empty);
        }

        // Of 10 by 10 by 10 around its place.
        private static Entity AddZone(MadeUpPlace place, float x)
        {
            Entity zone = place.AddSomebody(new Vector3(x, 0, 0));
            zone.Lowest = -HALF;
            zone.Highest = HALF;
            zone.Stops = Stops.Zone;
            return zone;
        }

        private static List<Entity> Find(MadeUpPlace place, Vector3 middle, Stops kind)
        {
            var found = new List<Entity>();
            place.Space.FindTouched(middle - HALF, middle + HALF, kind, found);
            return found;
        }
    }
}
