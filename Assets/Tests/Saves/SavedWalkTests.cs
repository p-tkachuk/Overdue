using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Who walks, and what he goes on with. The level is at its tick 500.</summary>
    internal sealed class SavedWalkTests : SaveTestBase
    {
        private const int BITS = 2, DOES = 3, CORNER = 4, ON_WAY = 82, OF_CORNER = 86, YAW = 90, REACH = 92, PLACE = 93;
        private const int UNTIL = 105;
        private const int WAITS = 4, RUNS = 8, SENT = 0x100, TURNS = 0x800, TURNED_AT_END = 0x8000, AFTER = 0x10000;
        private const int ON_A_WAY = 0x400000;

        [TestCase("character", true)]
        [TestCase("member", true)]
        [TestCase("flyer", true)]
        [TestCase("scavenger", false)]
        [TestCase("crate", false)]
        [TestCase("puppet", false)]
        [TestCase("path_corner", false)]
        public void WhoWalksHasARecordOfIt(string name, bool walks)
        {
            Assert.That(OnlyMade(new WrittenEntity(2, name)).Walk != null, Is.EqualTo(walks));
            Assert.That(OnlyMade(new WrittenEntity(2, name).Walks()).Walk != null, Is.EqualTo(walks));
        }

        [Test]
        public void TheLeaderHasOneTooAndDoesNothing()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Leader.Walks((DOES, 2));
            Level level = Read(save).Level(map);

            Assert.That(level.Leader.Walk, Is.Not.Null);
            Assert.That(level.Leader.Walk.Follows, Is.Null);
        }

        [Test]
        public void ARecordThatIsNotInUseSaysNothing()
        {
            WrittenEntity member = new WrittenEntity(2, "member").Walks((0, 0), (1, 0), (BITS, RUNS), (DOES, 2));
            WalkState walk = Walk(member);

            Assert.That(walk.IsRunning, Is.False);
            Assert.That(walk.Follows, Is.Null);
        }

        [Test]
        public void SomebodyGoesOnToHisCorner()
        {
            WalkState walk = Walk(Walker((DOES, 1), (CORNER, 1), (BITS, RUNS)), out Level level);

            Assert.That(walk.Corner, Is.SameAs(level.Find(4)));
            Assert.That(walk.IsRunning, Is.True);
            Assert.That(walk.IsOnWay, Is.False);
            Assert.That(walk.StandsUntil, Is.EqualTo(0));
            Assert.That(walk.Errand, Is.Null);
        }

        [TestCase(0, 1)]
        [TestCase(2, 1)]
        [TestCase(1, 2)]
        [TestCase(1, 3)]
        [TestCase(1, 4)]
        [TestCase(1, -1)]
        public void WhoFollowsNoPathHasNoCorner(int does, int corner) =>
            Assert.That(Walk(Walker((DOES, does), (CORNER, corner))).Corner, Is.Null);

        [Test]
        public void SomebodyWaitsUntilHisWaitIsOver()
        {
            WalkState walk = Walk(Walker((DOES, 1), (BITS, WAITS | TURNS), (UNTIL, 53.5f), (YAW, 135f)));

            Assert.That(walk.StandsUntil, Is.EqualTo(535));
            Assert.That(walk.TurnsTo, Is.EqualTo(135f));
        }

        [Test]
        public void SomebodyWhoWaitsNeedNotTurn()
        {
            WalkState walk = Walk(Walker((DOES, 1), (BITS, WAITS), (UNTIL, 53.5f), (YAW, 135f)));

            Assert.That(walk.StandsUntil, Is.EqualTo(535));
            Assert.That(walk.TurnsTo, Is.Null);
        }

        [Test]
        public void AYawOfNothingIsNoneForAWait()
        {
            WalkState walk = Walk(Walker((DOES, 1), (BITS, WAITS | TURNS), (UNTIL, 53.5f), (YAW, 0f)));

            Assert.That((walk.StandsUntil, walk.TurnsTo), Is.EqualTo((535L, (float?)null)));
        }

        [TestCase(WAITS | TURNS, 0f)]
        [TestCase(WAITS | TURNS, 49f)]
        [TestCase(WAITS | TURNS, 50f)]
        [TestCase(WAITS | TURNS, float.NaN)]
        [TestCase(TURNS, 53.5f)]
        public void WithoutATimeAheadHeGoesOnAtOnce(int bits, float until)
        {
            WalkState walk = Walk(Walker((DOES, 1), (BITS, bits), (UNTIL, until), (YAW, 135f)));

            Assert.That(walk.StandsUntil, Is.EqualTo(0));
            Assert.That(walk.TurnsTo, Is.Null);
        }

        [Test]
        public void OthersOfThePartyFollowTheLeaderOneBehindTheOther()
        {
            Level level = LevelOf(
                new SavedMap(), new WrittenEntity(9, "member").Walks((DOES, 2)), new WrittenEntity(4, "member").Walks((DOES, 2)),
                new WrittenEntity(6, "member").Walks());

            Assert.That(new[] { 4, 6, 9 }.Select(number => level.Find(number).Walk.Follows),
                Is.EqualTo(new[] { level.Leader, null, level.Leader }));
            Assert.That(level.Find(4).Walk.Distance, Is.EqualTo(96f));
            Assert.That(level.Find(9).Walk.Distance, Is.EqualTo(192f));
        }

        [TestCase(ON_A_WAY, 1, true)]
        [TestCase(ON_A_WAY, 0x101, true)]
        [TestCase(ON_A_WAY, 0x100, false)]
        [TestCase(0, 1, false)]
        public void AWayToTheCornerIsGoneOnWith(int bits, int isOnWay, bool expected)
        {
            WalkState walk = Walk(Walker((DOES, 1), (BITS, bits), (ON_WAY, isOnWay)));

            Assert.That(walk.IsOnWay, Is.EqualTo(expected));
            Assert.That(walk.Errand, Is.Null);
        }

        [Test]
        public void AtTheEndOfAWaySomebodyTurnsBack()
        {
            Assert.That(Walk(Walker((DOES, 1), (BITS, TURNED_AT_END), (YAW, 80f))).TurnsBackTo, Is.EqualTo(80f));
            Assert.That(Walk(Walker((DOES, 1), (YAW, 80f))).TurnsBackTo, Is.Null);
        }

        [Test]
        public void SomebodyIsSentToAPlace()
        {
            WalkState walk = Walk(Sent((BITS, SENT | RUNS)));

            Assert.That(walk.Errand.Place, Is.EqualTo(new Vector3(10f, 20f, 30f)));
            Assert.That(walk.Errand.Reach, Is.EqualTo(24f));
            Assert.That(walk.Errand.IsRunning, Is.True);
            Assert.That(walk.Errand.Yaw, Is.Null);
            Assert.That(walk.Errand.IsExact, Is.False);
            Assert.That(walk.Errand.IsThere, Is.False);
            Assert.That(walk.IsOnWay, Is.False);
        }

        [Test]
        public void SomebodyIsSentToAPlaceAndTurnedThere()
        {
            WalkState walk = Walk(Sent((BITS, SENT | TURNED_AT_END)));

            Assert.That(walk.Errand.Yaw, Is.EqualTo(45f));
            Assert.That(walk.Errand.IsExact, Is.True);
            Assert.That(walk.Errand.IsThere, Is.False);
            Assert.That(walk.Errand.IsRunning, Is.False);
        }

        [Test]
        public void SomebodyIsOnAWayToWhereHeIsSent()
        {
            WalkState walk = Walk(Sent((BITS, ON_A_WAY), (ON_WAY, 1)));

            Assert.That(walk.IsOnWay, Is.True);
            Assert.That(walk.Errand.Yaw, Is.EqualTo(45f));
            Assert.That(walk.Errand.IsExact, Is.True);
            Assert.That(walk.Errand.IsThere, Is.False);
        }

        [Test]
        public void WhoLeavesHisPathOnAWayNeedNotTurnThere()
        {
            WalkState walk = Walk(Sent((DOES, 1), (BITS, SENT | ON_A_WAY), (ON_WAY, 1), (OF_CORNER, 11f)));

            Assert.That(walk.IsOnWay, Is.True);
            Assert.That(walk.Errand.Yaw, Is.Null);
            Assert.That(walk.Errand.IsExact, Is.False);
        }

        [Test]
        public void SomebodyWhoIsThereOnlyTurns()
        {
            WalkState walk = Walk(Sent((BITS, TURNED_AT_END)));

            Assert.That(walk.Errand.IsThere, Is.True);
            Assert.That(walk.Errand.Yaw, Is.EqualTo(45f));
            Assert.That(walk.TurnsBackTo, Is.Null);
        }

        [TestCase(SENT, 10f, false)]
        [TestCase(SENT, 11f, true)]
        [TestCase(SENT | TURNED_AT_END, 10f, true)]
        [TestCase(ON_A_WAY, 11f, false)]
        [TestCase(TURNED_AT_END, 11f, false)]
        public void WhoFollowsAPathCanBeSentTooButNotToHisCorner(int bits, float x, bool isSent)
        {
            WalkState walk = Walk(Sent(
                (DOES, 1), (BITS, bits), (ON_WAY, 1), (OF_CORNER, x), (OF_CORNER + 1, 20f), (OF_CORNER + 2, 30f)));

            Assert.That(walk.Errand != null, Is.EqualTo(isSent));
            Assert.That(walk.Corner, Is.Not.Null);
        }

        [Test]
        public void WhoGoesAfterSomebodyIsNotSent() =>
            Assert.That(Walk(Sent((BITS, SENT | AFTER))).Errand, Is.Null);

        [Test]
        public void WhoHasNothingToDoIsNotSent() => Assert.That(Walk(Sent((BITS, RUNS))).Errand, Is.Null);

        private static WrittenEntity Walker(params (int, object)[] numbers) =>
            new WrittenEntity(2, "character").Walks(numbers);

        private static WrittenEntity Sent(params (int, object)[] numbers) => Walker(new (int, object)[]
        {
            (PLACE, 10f), (PLACE + 1, 20f), (PLACE + 2, 30f), (REACH, 24f), (YAW, 45f),
        }.Concat(numbers).ToArray());

        private WalkState Walk(WrittenEntity walker) => Walk(walker, out _);

        // There are corners with the numbers 3 and 4, and in the table a third that is not in the level any more, and the
        // first one again as one that is not used.
        private WalkState Walk(WrittenEntity walker, out Level level)
        {
            var map = new SavedMap();
            level = Read(new WrittenSave(map).WithCorners(3, 4, 60).WithUnusedCorner(3)
                .With(walker, new WrittenEntity(3, "path_corner"), new WrittenEntity(4, "path_corner"))).Level(map);
            return level.Find(walker.Number).Walk;
        }
    }
}
