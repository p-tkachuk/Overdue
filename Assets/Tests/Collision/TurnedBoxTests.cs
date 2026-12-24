using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Maps;
using static Overdue.Tests.MadeUpPlace;
using static Overdue.Tests.MadeUpSolids;

namespace Overdue.Tests
{
    /// <summary>How near a box, which stays upright, gets to a body that is turned.</summary>
    public sealed class TurnedBoxTests
    {
        private const float FAR = 200;

        // So little that by the sides of the body alone the box would be stopped.
        private const float CLEAR = 0.5f;

        // Its place is where it hangs.
        private static readonly Vector3 DOOR_LOWEST = new Vector3(0, -2, 0);
        private static readonly Vector3 DOOR_HIGHEST = new Vector3(48, 2, 90);

        [TestCase(45f)]
        [TestCase(-42f)]
        [TestCase(15f)]
        [TestCase(70f)]
        [TestCase(120f)]
        public void WhoPassesTheEndOfAnOpenDoorIsNotStopped(float yaw)
        {
            var angles = new Vector3(0, yaw, 0);
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(Vector3.Zero, angles, Block(DOOR_LOWEST, DOOR_HIGHEST));
            (Vector3 lowest, Vector3 highest) = Reach(DOOR_LOWEST, DOOR_HIGHEST, angles);

            foreach (float y in new[] { highest.Y + 16 + CLEAR, lowest.Y - 16 - CLEAR })
            {
                AssertPasses(place, new Vector3(-FAR, y, 5), new Vector3(FAR, y, 5));
                AssertPasses(place, new Vector3(FAR, y, 5), new Vector3(-FAR, y, 5));
            }

            foreach (float x in new[] { highest.X + 16 + CLEAR, lowest.X - 16 - CLEAR })
            {
                AssertPasses(place, new Vector3(x, -FAR, 5), new Vector3(x, FAR, 5));
                AssertPasses(place, new Vector3(x, FAR, 5), new Vector3(x, -FAR, 5));
            }
        }

        [TestCase(38f)]
        [TestCase(-65f)]
        public void WhoPassesOverUnderOrBesideATiltedLidIsNotStopped(float roll)
        {
            var angles = new Vector3(0, 0, roll);
            var lidLowest = new Vector3(-32, -100, 0);
            var lidHighest = new Vector3(32, 0, 16);
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(Vector3.Zero, angles, Block(lidLowest, lidHighest));
            (Vector3 lowest, Vector3 highest) = Reach(lidLowest, lidHighest, angles);

            foreach (float z in new[] { highest.Z + CLEAR, lowest.Z - 64 - CLEAR })
            {
                AssertPasses(place, new Vector3(0, -FAR, z), new Vector3(0, FAR, z));
            }

            foreach (float y in new[] { highest.Y + 16 + CLEAR, lowest.Y - 16 - CLEAR })
            {
                AssertPasses(place, new Vector3(0, y, FAR), new Vector3(0, y, -FAR));
            }
        }

        [TestCase(0.0003f)]
        [TestCase(0.0009f)]
        [TestCase(0.002f)]
        [TestCase(0.01f)]
        public void ASideThatLooksAlmostLikeAnotherMakesASolidNoLarger(float apart)
        {
            // One side of the wedge is there once more, turned by so little about one of its ends. It touches that end,
            // and at the other one it lies outside, by 500 times as much.
            Vector3 one = Vector3.Zero;
            var other = new Vector3(300, -400, 0);
            Vector3 aboutOne = Vector3.Normalize(new Vector3(-0.8f - 0.6f * apart, -0.6f + 0.8f * apart, 0));
            Vector3 aboutOther = Vector3.Normalize(new Vector3(-0.8f + 0.6f * apart, -0.6f - 0.8f * apart, 0));
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(
                Vector3.Zero, new Vector3(0, 45, 0), Wedge(new SolidSide(aboutOne, Vector3.Dot(aboutOne, one), null)));
            place.AddBody(
                new Vector3(0, 0, 500), new Vector3(0, 45, 0),
                Wedge(new SolidSide(aboutOther, Vector3.Dot(aboutOther, other), null)));
            float half = MathF.Sqrt(0.5f);
            var end = new Vector3(700 * half, -100 * half, 0);

            Meeting atOther = place.Walk(end + new Vector3(0, -FAR, 5), end + new Vector3(0, FAR, 5));
            Meeting atOne = place.Walk(new Vector3(-FAR, 0, 505), new Vector3(FAR, 0, 505));

            AssertNear(atOther.Place, end + new Vector3(0, -16 - GAP, 5));
            AssertNear(atOne.Place, new Vector3(-16 - GAP, 0, 505));
        }

        [TestCase(0.07f)]
        [TestCase(5f)]
        public void ASideThatTheSolidDoesNotReachStopsNobody(float above)
        {
            // A roof whose ridge lies below the side that looks up.
            Vector3 slope = Vector3.Normalize(new Vector3(0, 1, 1));
            var place = new MadeUpPlace(Floor(-900));
            Solid around = Block(new Vector3(-50, -20, 0), new Vector3(50, 20, 20 + above));
            place.AddBody(Vector3.Zero, new Vector3(0, 90, 0), new Solid(around.Matter, around.Sides
                .Append(new SolidSide(slope, slope.Z * 20, null))
                .Append(new SolidSide(new Vector3(0, -slope.Y, slope.Z), slope.Z * 20, null)).ToArray()));

            Meeting meeting = place.Walk(new Vector3(0, 0, FAR), Vector3.Zero);

            AssertNear(meeting.Place, new Vector3(0, 0, 20 + GAP));
            AssertNear(meeting.Normal, Vector3.UnitZ);
            Assert.That(meeting.Distance, Is.EqualTo(20f).Within(NEARLY));
        }

        [Test]
        public void WhoStandsBesideTheEndOfADoorIsNotInIt()
        {
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(Vector3.Zero, new Vector3(0, 45, 0), Block(DOOR_LOWEST, DOOR_HIGHEST));

            Meeting meeting = place.Walk(new Vector3(30, 53, 5), new Vector3(30, 100, 5));

            Assert.That(meeting.BeginsInside, Is.False);
        }

        [TestCase(38f)]
        [TestCase(-27f)]
        public void ABoxStandsUprightOnATiltedFloor(float roll)
        {
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(
                Vector3.Zero, new Vector3(0, 0, roll), Block(new Vector3(-200, -300, -16), new Vector3(200, 300, 0)));

            Meeting meeting = place.Walk(new Vector3(0, 0, FAR), new Vector3(0, 0, -100));

            // It stands on the edge of its foot, 16 from its middle.
            double tilt = Math.Abs(roll) * Math.PI / 180;
            double height = 16 * Math.Tan(tilt) + GAP / Math.Cos(tilt);
            AssertNear(meeting.Place, new Vector3(0, 0, (float)height));
        }

        [TestCase(0f, 0f, 90f)]
        [TestCase(0f, 90f, 0f)]
        [TestCase(90f, 0f, 0f)]
        public void TheSidesOfABodyTurnedByAQuarterLookWhereTheyStand(float pitch, float yaw, float roll)
        {
            var place = new MadeUpPlace(Floor(-900));
            Solid block = Block(new Vector3(-10, -20, -30), new Vector3(10, 20, 30));
            place.AddBody(Vector3.Zero, new Vector3(pitch, yaw, roll), block);

            foreach (Vector3 axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
            {
                AssertNear(place.Look(axis * 100, Vector3.Zero).Normal, axis);
                AssertNear(place.Look(axis * -100, Vector3.Zero).Normal, -axis);
            }
        }

        [Test]
        public void ABoxBesideItsPlaceMeetsATurnedBodyToo()
        {
            var place = new MadeUpPlace(Floor(-900));
            place.AddBody(
                Vector3.Zero, new Vector3(0, 90, 0), Block(new Vector3(-100, -10, 0), new Vector3(100, 10, 90)));

            Meeting meeting = place.Space.Move(
                new Vector3(-FAR, 0, 5), new Vector3(FAR, 0, 5), new Vector3(20, -12, 0), new Vector3(36, 12, 62), All);

            AssertNear(meeting.Place, new Vector3(-10 - 36 - GAP, 0, 5));
        }

        // Seen from above a triangle with its corners at (0, 0), (600, 0) and (300, -400).
        private static Solid Wedge(SolidSide more)
        {
            Solid around = Block(new Vector3(0, -400, 0), new Vector3(600, 0, 16));
            return new Solid(around.Matter, around.Sides.Append(new SolidSide(new Vector3(-0.8f, -0.6f, 0), 0, null))
                .Append(new SolidSide(new Vector3(0.8f, -0.6f, 0), 480, null)).Append(more).ToArray());
        }

        private static void AssertPasses(MadeUpPlace place, Vector3 from, Vector3 to) =>
            AssertWentAllTheWay(place.Walk(from, to), to);

        // How far a block reaches along the axes when it is turned about one of them.
        private static (Vector3 Lowest, Vector3 Highest) Reach(Vector3 lowest, Vector3 highest, Vector3 angles)
        {
            const float RADIANS = MathF.PI / 180;
            Matrix4x4 turn = Matrix4x4.CreateRotationX(angles.Z * RADIANS)
                * Matrix4x4.CreateRotationY(angles.X * RADIANS) * Matrix4x4.CreateRotationZ(angles.Y * RADIANS);
            Vector3[] corners = Enumerable.Range(0, 8).Select(corner => Vector3.Transform(
                new Vector3(
                    (corner & 1) == 0 ? lowest.X : highest.X, (corner & 2) == 0 ? lowest.Y : highest.Y,
                    (corner & 4) == 0 ? lowest.Z : highest.Z),
                turn)).ToArray();
            return (corners.Aggregate(Vector3.Min), corners.Aggregate(Vector3.Max));
        }
    }
}
