using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>How somebody goes over open ground, and when he does not.</summary>
    [TestFixture]
    internal sealed class WalkPaceTests
    {
        private static readonly Vector3 FAR = new Vector3(3000f, 0f, 0f);

        // The corner that he goes to is far away, straight ahead or to the left.
        private static Street To(Vector3 place)
        {
            var street = new Street();
            street.AddCorner("far", place, "target", "home");
            street.AddCorner("home", Vector3.Zero, "target", "far");
            return street;
        }

        [TestCase(1f)]
        [TestCase(5f)]
        [TestCase(8f)]
        [TestCase(32f)]
        public void HisSpeedIsWhatHeGoesInATick(float speed)
        {
            Street street = To(FAR);
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero, speed), 25);
            Assert.That(places[25].X - places[5].X, Is.EqualTo(20f * speed).Within(0.01f * speed));
            Assert.That(places[25].Y, Is.Zero.Within(0.01f));
        }

        [Test]
        public void HeSetsOutWithHalfAStep()
        {
            Street street = To(FAR);
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 4);
            Assert.That(places[1].X, Is.EqualTo(4f).Within(0.05f));
            Assert.That(places[2].X - places[1].X, Is.InRange(7.6f, 8f));
            Assert.That(places[4].X - places[3].X, Is.EqualTo(8f).Within(0.05f));
        }

        [Test]
        public void HeFacesTheWayHeGoes()
        {
            var place = new Vector3(1000f, -1700f, 0f);
            Street street = To(place);
            Entity who = street.AddWalker("far", Vector3.Zero);
            who.PutAt(who.Place, new Vector3(3f, 90f, 5f));
            street.Pass(10);
            Assert.That(Street.Apart(who.Angles.Y, -59.5f), Is.LessThan(1.5f));
            Assert.That(who.Angles.Y % 1f, Is.Zero, "Whole degrees.");
            Assert.That(who.Angles.X, Is.EqualTo(3f));
            Assert.That(who.Angles.Z, Is.EqualTo(5f));
            Assert.That(who.Velocity.Length(), Is.EqualTo(80f).Within(0.5f));
            Assert.That(Vector3.Dot(Vector3.Normalize(who.Velocity), Vector3.Normalize(place)), Is.GreaterThan(0.999f));
        }

        [Test]
        public void HeIsDrawnOnHisWay()
        {
            Street street = To(FAR);
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Pass(5);
            Assert.That(who.Place.X - who.PlaceBefore.X, Is.EqualTo(8f).Within(0.1f));
        }

        [TestCase(5f, 3.1f)]
        [TestCase(8f, 3.85f)]
        [TestCase(32f, 9.23f)]
        public void HeTurnsInACurve(float speed, float most)
        {
            var street = new Street();
            street.AddCorner("one", new Vector3(20f * speed, 0f, 0f), "target", "two");
            street.AddCorner("two", new Vector3(20f * speed, 3000f, 0f), "target", "one");
            Entity who = street.AddWalker("one", Vector3.Zero, speed);
            List<Vector3> places = street.Watch(who, 60);
            float largest = 0f;
            for (int tick = 6; tick <= 60; tick++)
            {
                Vector3 step = places[tick] - places[tick - 1];
                Vector3 before = places[tick - 1] - places[tick - 2];
                Assert.That(step.Length(), Is.InRange(speed / 2f - 0.01f, speed + 0.01f), $"tick {tick}");
                largest = MathF.Max(largest, Vector3.Distance(step, before));
            }

            Assert.That(largest, Is.InRange(most * 0.85f, most + 0.1f), "How much his step changes in a tick.");
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(5f));
        }

        [Test]
        public void WhoRunsTurnsNearlyOnTheSpot()
        {
            var street = new Street();
            street.AddCorner("one", new Vector3(100f, 0f, 0f), "target", "*two");
            street.AddCorner("*two", new Vector3(1000f, 0f, 0f), "target", "*three");
            street.AddCorner("*three", new Vector3(1000f, 3000f, 0f), "target", "one");
            Entity who = street.AddWalker("one", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Walk.Corner.Words["targetname"] == "*three");
            Vector3 there = who.Place;
            for (int tick = 0; tick < 4; tick++)
            {
                Vector3 before = who.Place;
                street.Pass();
                Assert.That(Street.Between(before, who.Place), Is.EqualTo(24f).Within(0.01f));
            }

            Assert.That(who.Place.X - there.X, Is.LessThan(48f));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(5f));
        }

        [Test]
        public void HeComesBackAlsoWhenItIsStraightBack()
        {
            var street = new Street();
            street.AddRound(Vector3.Zero, new Vector3(200f, 0f, 0f));
            Entity who = street.AddWalker("c1", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Walk.Corner.Words["targetname"] == "c0");
            Vector3 there = who.Place;
            street.Pass(12);
            Assert.That(who.Place.X, Is.LessThan(there.X), "He is on his way back.");
            street.Until(() => who.Walk.Corner.Words["targetname"] == "c1", 40);
        }

        [Test]
        public void HeStandsWhileHeIsKept()
        {
            Street street = To(FAR);
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Pass(10);
            who.Walk.IsKept = true;
            Vector3 place = who.Place;
            street.Pass(10);
            Assert.That(who.Place, Is.EqualTo(place));
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero));
            who.Walk.IsKept = false;
            street.Pass();
            Assert.That(who.Place.X - place.X, Is.EqualTo(4f).Within(0.05f), "He sets out as from rest.");
        }

        [Test]
        public void HeStandsWhileABattleHasTheLeader()
        {
            Street street = To(FAR);
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Pass(10);
            street.Holds.Take(Holder.Battle, Things.Leader);
            Vector3 place = who.Place;
            street.Pass(10);
            Assert.That(who.Place, Is.EqualTo(place));
            street.Holds.LetGo(Holder.Battle, Things.Leader);
            street.Holds.Take(Holder.Talk, Things.Leader);
            street.Pass(10);
            Assert.That(who.Place.X - place.X, Is.GreaterThan(70f), "A talk of the leader's is nothing to him.");
        }

        [TestCase(Driver.Talk)]
        [TestCase(Driver.Scene)]
        public void HeGoesOnFromWhereAnotherLeavesHim(Driver driver)
        {
            Street street = To(FAR);
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Pass(10);
            who.Take(driver);
            street.Pass(3);
            who.PutAt(new Vector3(3000f, 700f, Street.OVER), new Vector3(0f, 10f, 0f));
            who.Velocity = new Vector3(500f, 0f, 0f);
            street.Pass(3);
            Assert.That(who.Place.Y, Is.EqualTo(700f));
            who.LetGo(driver);
            street.Pass();
            Assert.That(Street.Between(who.Place, new Vector3(3000f, 700f, 0f)), Is.EqualTo(4f).Within(0.05f));
            street.Pass(10);
            Assert.That(who.Place.Y, Is.LessThan(640f));
        }

        [Test]
        public void AWaitGoesOnWhileAnotherHasHim()
        {
            var street = new Street();
            street.AddCorner("c0", Vector3.Zero, "target", "c1", "wait", "2");
            street.AddCorner("c1", FAR, "target", "c0");
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Pass(3);
            who.Take(Driver.Talk);
            street.Pass(40);
            who.LetGo(Driver.Talk);
            street.Pass(3);
            Assert.That(who.Velocity.X, Is.GreaterThan(0f));
        }
    }
}
