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
    /// <summary>Bodies that are turned, as doors are.</summary>
    public sealed class TurnedTests
    {
        private static readonly Vector3 PLACE = new Vector3(500, -300, 200);

        // Longest along X, then along Z, and shortest along Y. Its place is one of its corners.
        private static readonly Solid BEAM = Block(Vector3.Zero, new Vector3(100, 10, 20));

        [TestCase(0f, 0f, 90f, 0, -20, 0, 100, 0, 10, TestName = "ARollTurnsYUpToZ")]
        [TestCase(90f, 0f, 0f, 0, 0, -100, 20, 10, 0, TestName = "APitchTurnsXDownToMinusZ")]
        [TestCase(0f, 90f, 0f, -10, 0, 0, 0, 100, 20, TestName = "AYawTurnsXToY")]
        [TestCase(90f, 90f, 90f, 0, 0, -100, 20, 10, 0, TestName = "TheRollComesFirstAndTheYawLast")]
        [TestCase(0f, -90f, -90f, 0, -100, -10, 20, 0, 0, TestName = "TurningBackIsTheOtherWay")]
        public void ItReachesFromHereToThere(
            float pitch, float yaw, float roll, int x, int y, int z, int toX, int toY, int toZ)
        {
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(PLACE, new Vector3(pitch, yaw, roll), BEAM);
            Vector3 lowest = PLACE + new Vector3(x, y, z);
            Vector3 highest = PLACE + new Vector3(toX, toY, toZ);
            Vector3 middle = (lowest + highest) / 2;

            foreach (Vector3 axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
            {
                AssertNear(place.Look(middle - axis * 200, middle).Place * axis, (lowest - axis * GAP) * axis);
                AssertNear(place.Look(middle + axis * 200, middle).Place * axis, (highest + axis * GAP) * axis);
            }
        }

        [Test]
        public void ALineMeetsItAtAnyAngle()
        {
            var place = new MadeUpPlace(Floor(-900));
            Entity door = place.AddBody(PLACE, new Vector3(20, 30, 40), BEAM);
            // Onto the middle of the side that looks along Y: roll, pitch and yaw one after the other.
            Vector3 middle = PLACE + Turn(new Vector3(50, 10, 10), 20, 30, 40);
            Vector3 normal = Turn(Vector3.UnitY, 20, 30, 40);

            Meeting meeting = place.Look(middle + normal * 100, middle - normal * 100);

            Assert.That(meeting.Entity, Is.SameAs(door));
            AssertNear(meeting.Place, middle + normal * GAP);
            AssertNear(meeting.Normal, normal);
            Assert.That(meeting.Distance, Is.EqualTo(Vector3.Dot(normal, middle)).Within(NEARLY));
            Assert.That(meeting.Picture, Is.EqualTo("textures/plain"));
        }

        [Test]
        public void ABoxMeetsAHalfOpenDoor()
        {
            var place = new MadeUpPlace(Floor(0));
            Solid door = Block(new Vector3(-10, -300, 0), new Vector3(10, 300, 90));
            place.AddBody(new Vector3(0, 0, 1), new Vector3(0, 45, 0), door);

            Meeting meeting = place.Walk(new Vector3(-200, 0, 5), new Vector3(200, 0, 5));

            // The door's side lies 10 before its middle, the box's edge 16 * sqrt(2) before its own.
            AssertNear(meeting.Place, new Vector3(-(10 + GAP) * MathF.Sqrt(2) - 32, 0, 5));
            AssertNear(meeting.Normal, -Vector3.Normalize(new Vector3(1, 1, 0)));
        }

        [Test]
        public void WhoSlidesAlongAHalfOpenDoorNeverGetsIntoIt()
        {
            var place = new MadeUpPlace(Floor(0));
            Solid door = Block(new Vector3(-10, -900, 0), new Vector3(10, 900, 90));
            place.AddBody(new Vector3(0, 0, 1), new Vector3(0, 33, 0), door);
            Meeting meeting = place.Walk(new Vector3(-200, 0, 5), new Vector3(200, 0, 5));
            Vector3 normal = meeting.Normal;
            float distance = meeting.Distance + 16 * (Math.Abs(normal.X) + Math.Abs(normal.Y));
            Vector3 along = new Vector3(-normal.Y, normal.X, 0) * 7.3f;
            Vector3 at = meeting.Place;
            for (int step = 0; step < 2000; step++)
            {
                Meeting slide = place.Walk(at, at + (step / 50 % 2 == 0 ? along : -along) - normal * (step % 7 * 0.1f));
                Assert.That(slide.BeginsInside, Is.False, $"in the door after {step} steps");
                at = slide.Place;
                at = place.Walk(at, at + (step / 50 % 2 == 0 ? along : -along)).Place;
            }

            Assert.That(Vector3.Dot(normal, at) - distance, Is.GreaterThan(GAP - 0.003f));
        }

        [TestCase(0f, 0f, 90f)]
        [TestCase(90f, 90f, 0f)]
        [TestCase(0f, 0f, -90f)]
        public void TheBoxStaysUprightWhenTheBodyTips(float pitch, float yaw, float roll)
        {
            // A lid of 100 by 100 by 4 that hangs on edge in the map, and is turned to lie flat.
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(
                new Vector3(0, 0, 100), new Vector3(pitch, yaw, roll),
                pitch != 0
                    ? Block(new Vector3(-2, -50, -50), new Vector3(2, 50, 50))
                    : Block(new Vector3(-50, -2, -50), new Vector3(50, 2, 50)));

            Meeting up = place.Walk(new Vector3(0, 0, 10), new Vector3(0, 0, 200));
            Vector3 beyond = new Vector3(200, 0, 30);
            Meeting under = place.Walk(new Vector3(-200, 0, 30), beyond);
            Meeting beside = place.Walk(new Vector3(-200, 0, 60), new Vector3(200, 0, 60));

            AssertNear(up.Place, new Vector3(0, 0, 98 - 64 - GAP));
            AssertWentAllTheWay(under, beyond);
            AssertNear(beside.Place, new Vector3(-66 - GAP, 0, 60));
        }

        [Test]
        public void WhoIsInATurnedBodyIsToldSo()
        {
            var place = new MadeUpPlace(Floor(-900));
            Entity door = place.AddBody(PLACE, new Vector3(0, 60, 0), BEAM);
            Vector3 middle = PLACE + Turn(new Vector3(50, 5, 10), 0, 60, 0);
            Vector3 outside = middle + Turn(new Vector3(0, 90, 0), 0, 60, 0);

            Meeting meeting = place.Look(middle, outside);

            Assert.That(meeting.BeginsIn, Is.SameAs(door));
            Assert.That(meeting.StaysInside, Is.False);
            AssertWentAllTheWay(meeting, outside);
        }

        private static Vector3 Turn(Vector3 corner, double pitch, double yaw, double roll)
        {
            (double x, double y, double z) = (corner.X, corner.Y, corner.Z);
            (y, z) = Turn(y, z, roll);
            (z, x) = Turn(z, x, pitch);
            (x, y) = Turn(x, y, yaw);
            return new Vector3((float)x, (float)y, (float)z);
        }

        // 90 degrees turn the first to the second.
        private static (double, double) Turn(double first, double second, double degrees)
        {
            double sine = Math.Sin(degrees * Math.PI / 180);
            double cosine = Math.Cos(degrees * Math.PI / 180);
            return (first * cosine - second * sine, first * sine + second * cosine);
        }
    }
}
