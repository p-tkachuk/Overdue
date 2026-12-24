using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using static Overdue.Tests.MadeUpPlace;
using static Overdue.Tests.MadeUpSolids;

namespace Overdue.Tests
{
    /// <summary>What a move says when it begins inside of something.</summary>
    public sealed class InsideTests
    {
        private static readonly Solid HILL = Block(new Vector3(-100, -100, 0), new Vector3(100, 100, 200));

        [Test]
        public void WhatItBeginsInDoesNotStopIt()
        {
            var place = new MadeUpPlace(HILL);
            Vector3 to = new Vector3(300, 0, 50);

            Meeting meeting = place.Walk(new Vector3(0, 0, 50), to);

            AssertWentAllTheWay(meeting, to);
            Assert.That(meeting.BeginsInMap, Is.True);
            Assert.That(meeting.BeginsIn, Is.Null);
            Assert.That(meeting.StaysInside, Is.False);
        }

        [Test]
        public void WhoEndsInItHasNeverGotOut()
        {
            var place = new MadeUpPlace(HILL);
            Vector3 to = new Vector3(80, 0, 50);

            Meeting meeting = place.Walk(new Vector3(0, 0, 50), to);

            AssertWentAllTheWay(meeting, to);
            Assert.That(meeting.StaysInside, Is.True);
        }

        [Test]
        public void WhoGetsFromOneIntoAnotherHasGotOutOfTheFirst()
        {
            var place = new MadeUpPlace(
                Block(new Vector3(-50, -50, 0), new Vector3(50, 50, 200)),
                Block(new Vector3(200, -50, 0), new Vector3(250, 50, 200)));

            Meeting meeting = place.Look(new Vector3(0, 0, 50), new Vector3(220, 0, 50));

            Assert.That(meeting.BeginsInMap, Is.True);
            Assert.That(meeting.StaysInside, Is.False);
            AssertNear(meeting.Place, new Vector3(200 - GAP, 0, 50));
        }

        [Test]
        public void WhoMovesInSomebodyStaysInHim()
        {
            var place = new MadeUpPlace(Floor(-900));
            Entity other = place.AddSomebody(Vector3.Zero);

            Meeting meeting = place.Look(new Vector3(0, 0, 5), new Vector3(9, 0, 5));

            Assert.That(meeting.BeginsIn, Is.SameAs(other));
            Assert.That(meeting.StaysInside, Is.True);
        }

        [Test]
        public void WhoMovesIsNotToldThatHeIsInHimself()
        {
            var place = new MadeUpPlace(Floor(0));
            var at = new Vector3(0, 0, 1);
            Entity self = place.AddSomebody(at);

            Meeting without = place.Walk(at, new Vector3(5, 0, 1), Stopping(Matter.Solid, self));
            Meeting noBoxes = place.Walk(at, new Vector3(5, 0, 1), new Obstacles(Matter.Solid, Matter.Solid));

            Assert.That(without.BeginsInside || without.StaysInside, Is.False);
            Assert.That(noBoxes.BeginsInside || noBoxes.StaysInside, Is.False);
        }

        [Test]
        public void SomethingElseStopsItAllTheSame()
        {
            var place = new MadeUpPlace(
                HILL, Block(new Vector3(200, -100, 0), new Vector3(220, 100, 200), Matter.Solid, "textures/other"));

            Meeting meeting = place.Walk(new Vector3(0, 0, 50), new Vector3(400, 0, 50));

            AssertNear(meeting.Place, new Vector3(184 - GAP, 0, 50));
            Assert.That(meeting.Picture, Is.EqualTo("textures/other"));
            Assert.That(meeting.BeginsInMap, Is.True);
            Assert.That(meeting.StaysInside, Is.False);
        }

        [Test]
        public void WhetherItStaysGoesByTheEndOfTheWay()
        {
            var place = new MadeUpPlace(
                HILL, Block(new Vector3(50, -100, 0), new Vector3(60, 100, 200), Matter.Window));
            Obstacles both = Stopping(Matter.Solid | Matter.Window);

            Meeting within = place.Look(new Vector3(0, 0, 50), new Vector3(90, 0, 50), both);
            Meeting beyond = place.Look(new Vector3(0, 0, 50), new Vector3(101, 0, 50), both);

            AssertNear(within.Place, new Vector3(50 - GAP, 0, 50));
            AssertNear(beyond.Place, within.Place);
            Assert.That(within.StaysInside, Is.True);
            Assert.That(beyond.StaysInside, Is.False);
        }

        [Test]
        public void WhoTouchesAFloorExactlyIsInIt()
        {
            var place = new MadeUpPlace(Floor(0));
            Vector3 to = new Vector3(0, 0, -40);

            Meeting meeting = place.Walk(Vector3.Zero, to);

            AssertWentAllTheWay(meeting, to);
            Assert.That(meeting.BeginsInMap, Is.True);
        }

        [Test]
        public void WhoIsLiftedALittleStandsOnIt()
        {
            var place = new MadeUpPlace(Floor(0));
            Vector3 lifted = new Vector3(0, 0, 0.01f);

            Meeting meeting = place.Walk(lifted, new Vector3(0, 0, -40));

            Assert.That(meeting.IsStopped, Is.True);
            Assert.That(meeting.Place, Is.EqualTo(lifted));
            Assert.That(meeting.BeginsInside, Is.False);
        }

        [Test]
        public void ItTellsWhatItIsInWhenItIsStoppedAtOnce()
        {
            // In somebody who stands in a wall, right before it and farther off.
            var place = new MadeUpPlace(Block(new Vector3(20, -100, 0), new Vector3(30, 100, 200)));
            Entity other = place.AddSomebody(new Vector3(10, 0, 0));
            var to = new Vector3(24, 0, 50);

            Meeting atOnce = place.Look(new Vector3(20 - GAP / 2, 0, 50), to);
            Meeting later = place.Look(new Vector3(5, 0, 50), to);

            Assert.That(atOnce.Share, Is.EqualTo(0f));
            AssertNear(later.Place, new Vector3(20 - GAP, 0, 50));
            foreach (Meeting meeting in new[] { atOnce, later })
            {
                Assert.That(meeting.Entity, Is.Null);
                Assert.That(meeting.BeginsIn, Is.SameAs(other));
                Assert.That(meeting.StaysInside, Is.True);
                Assert.That(meeting.BeginsInMap, Is.False);
            }
        }

        [Test]
        public void ItNamesTheFirstOfThoseItBeginsIn()
        {
            var place = new MadeUpPlace(Floor(0));
            place.AddSomebody(new Vector3(100, 0, 1));
            Entity first = place.AddSomebody(new Vector3(10, 0, 1));
            place.AddSomebody(new Vector3(0, 0, 1));

            Meeting meeting = place.Walk(new Vector3(0, 0, 1), new Vector3(0, 200, 1));

            Assert.That(meeting.BeginsIn, Is.SameAs(first));
            Assert.That(meeting.BeginsInMap, Is.False);
            Assert.That(meeting.IsStopped, Is.False);
        }

        [Test]
        public void AMoveWithoutLengthOnlyAsksWhatItIsIn()
        {
            var place = new MadeUpPlace(HILL);
            Entity other = place.AddSomebody(new Vector3(200, 0, 0));
            Vector3 clear = new Vector3(0, 300, 0);
            Vector3 beside = new Vector3(232.01f, 0, 0);

            Meeting inHill = place.Walk(new Vector3(0, 0, 50), new Vector3(0, 0, 50));
            Meeting inOther = place.Walk(new Vector3(210, 0, 0), new Vector3(210, 0, 0));
            Meeting nowhere = place.Walk(clear, clear);
            Meeting near = place.Walk(beside, beside);

            Assert.That(inHill.BeginsInMap && inHill.StaysInside && !inHill.IsStopped, Is.True);
            Assert.That(inOther.BeginsIn, Is.SameAs(other));
            Assert.That(inOther.StaysInside && !inOther.IsStopped, Is.True);
            Assert.That(nowhere.BeginsInside || nowhere.StaysInside || nowhere.IsStopped, Is.False);
            Assert.That(near.BeginsInside || near.IsStopped, Is.False);
        }
    }
}
