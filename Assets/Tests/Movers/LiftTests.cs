using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>The lift, which goes up with who steps onto it.</summary>
    public sealed class LiftTests
    {
        private const float HEIGHT = 89f;
        private const float HALF = 2f;

        private static readonly Vector3 UP = new Vector3(0f, 0f, HEIGHT);
        private static readonly Vector3 AWAY = new Vector3(600f, 0f, OVER);

        private MoverLevel level;
        private Entity lift, leader;

        [SetUp]
        public void SetUp()
        {
            level = new MoverLevel();
            lift = level.AddPlatform("func_plat", "origin", "0 0 89", "height", "89");
            lift.PutAt(Vector3.Zero, Vector3.Zero);
            Entity zone = level.Add("lift_zone");
            zone.Lowest = new Vector3(-26f, -26f, 1f);
            zone.Highest = new Vector3(26f, 26f, 98f);
            zone.Stops = Stops.Zone;
            leader = level.AddLeader(AWAY);
        }

        [Test]
        public void ItStaysDownAsLongAsNobodyComes()
        {
            level.Stay(50);

            AssertNear(lift.Place, Vector3.Zero);
        }

        [Test]
        public void OthersDoNotCallIt()
        {
            Entity walker = level.AddWalker(new Vector3(0f, 0f, OVER));

            level.TouchZones(walker);
            level.Pass(20);

            AssertNear(lift.Place, Vector3.Zero);
        }

        [Test]
        public void ItGoesUpWithHim()
        {
            leader.PutAt(new Vector3(0f, 0f, OVER), Vector3.Zero);

            Assert.That(StayUntil(HEIGHT), Is.InRange(8, 13));

            AssertNear(lift.Place, UP);
            AssertNear(leader.Place, UP + new Vector3(0f, 0f, OVER), 0.1f);
            Assert.That(level.Machine.Heard, Is.Empty);
        }

        [Test]
        public void ItSetsOutAndArrivesSoftly()
        {
            leader.PutAt(new Vector3(0f, 0f, OVER), Vector3.Zero);
            var steps = new List<float>();
            for (int tick = 0; tick < 50 && lift.Place.Z < HEIGHT; tick++)
            {
                float before = lift.Place.Z;
                level.Stay(1);
                if (lift.Place.Z > before)
                {
                    steps.Add(lift.Place.Z - before);
                }
            }

            AssertNear(lift.Place, UP);
            Assert.That(steps, Has.All.LessThan(20.5f));
            Assert.That(steps[0], Is.LessThan(5.5f));
            Assert.That(steps[steps.Count - 1], Is.LessThan(12f));
            for (int index = 1; index < steps.Count; index++)
            {
                Assert.That(steps[index] - steps[index - 1], Is.LessThan(5.5f));
            }
        }

        [Test]
        public void UpThereItWaitsUntilHeHasLeftIt()
        {
            leader.PutAt(new Vector3(0f, 0f, OVER), Vector3.Zero);
            StayUntil(HEIGHT);
            level.Stay(60);
            AssertNear(lift.Place, UP);

            leader.PutAt(AWAY, Vector3.Zero);
            Assert.That(TicksUntilItLeaves(), Is.InRange(9, 13));

            StayUntil(0f);
            level.Stay(60);
            AssertNear(lift.Place, Vector3.Zero);
        }

        [Test]
        public void WhenNobodyIsThereItComesDownAfterThreeSeconds()
        {
            leader.PutAt(new Vector3(0f, 0f, OVER), Vector3.Zero);
            level.Stay(3);
            leader.PutAt(AWAY, Vector3.Zero);
            StayUntil(HEIGHT);

            Assert.That(TicksUntilItLeaves(), Is.InRange(29, 33));
        }

        // He is 64 high, and under the ceiling there is room for him until the lift is at 56.
        [Test]
        public void WhenHeHasNoRoomItGoesBack()
        {
            level.AddBlock(new Vector3(-100f, -100f, 120f), new Vector3(100f, 100f, 140f));
            leader.PutAt(new Vector3(0f, 0f, OVER), Vector3.Zero);
            level.Stay(4);
            Assert.That(lift.Place.Z, Is.GreaterThan(0f));

            // Nobody touches the zone any more, so that it does not go up again.
            float highest = 0f;
            for (int tick = 0; tick < 30; tick++)
            {
                level.Pass(1);
                highest = System.MathF.Max(highest, lift.Place.Z);
            }

            Assert.That(highest, Is.InRange(30f, 58f));
            AssertNear(lift.Place, Vector3.Zero);
            Assert.That(leader.Place.Z, Is.EqualTo(OVER).Within(HALF));
        }

        // It is 10 high.
        [Test]
        public void WithoutAHeightItGoesByItsOwnLessALip()
        {
            var other = new MoverLevel();
            Entity low = other.AddPlatform("func_plat", "origin", "0 0 6", "lip", "4");
            low.PutAt(Vector3.Zero, Vector3.Zero);
            Entity zone = other.Add("lift_zone");
            zone.Lowest = new Vector3(-26f, -26f, 1f);
            zone.Highest = new Vector3(26f, 26f, 98f);
            zone.Stops = Stops.Zone;
            other.AddLeader(new Vector3(0f, 0f, OVER));

            other.Stay(30);

            AssertNear(low.Place, new Vector3(0f, 0f, 6f));
        }

        [Test]
        public void AUseDoesNothing()
        {
            level.Pass(2);

            level.Use(lift, leader);
            level.Stay(20);

            AssertNear(lift.Place, Vector3.Zero);
        }

        private int StayUntil(float height)
        {
            for (int ticks = 0; ticks < 100; ticks++)
            {
                if (System.MathF.Abs(lift.Place.Z - height) < NEARLY)
                {
                    return ticks;
                }

                level.Stay(1);
            }

            throw new AssertionException($"The lift is at {lift.Place.Z}, and not at {height}.");
        }

        private int TicksUntilItLeaves()
        {
            for (int ticks = 1; ticks < 100; ticks++)
            {
                level.Stay(1);
                if (lift.Place.Z < HEIGHT - NEARLY)
                {
                    return ticks;
                }
            }

            throw new AssertionException("The lift stays up.");
        }
    }
}
