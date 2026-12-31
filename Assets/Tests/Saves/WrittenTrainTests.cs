using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>A train between the corners 3, 4 and 5, which are 100 apart along X. Its lowest corner is at -8 -8 -8.</summary>
    internal sealed class WrittenTrainTests : WriteTestBase
    {
        private const int NOBODY = WrittenEntity.NOBODY;
        private const int LEFT_FOR = 1644, TARGET = 998, NOT_TOUCHED = 1680, NEXT = 1696, TIME = 1772, WAIT = 1984;
        private const float LATER = 50.1f;

        [TestCase(true)]
        [TestCase(false)]
        public void ItGoesToItsCorner(bool hasFired)
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 4);
                one.Mover.HasFired = hasFired;
                PutLowestAt(one, 170f);
            });

            Assert.That((train.Whole(200), train.Whole(LEFT_FOR), train.Text(TARGET), train.Whole(NOT_TOUCHED), train.Float(WAIT)),
                Is.EqualTo((9, 4, "third", hasFired ? NOBODY : 4, 2.5f)));
            Assert.That((train.Float(TIME), train.Whole(NEXT), train.Whole(2024)), Is.EqualTo((LATER, 30, 58)));
            Assert.That((train.Three(1992), train.Float(2016), train.Three(1860)), Is.EqualTo((Vector3.UnitX, 30f, Vector3.Zero)));
        }

        [Test]
        public void OneThatIsNearlyThereHasASpeedSoThatItDoesNotSeemToWait()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 4);
                PutLowestAt(one, 200.5f);
            });

            Assert.That((train.Whole(LEFT_FOR), train.Three(1860), train.Float(2016)), Is.EqualTo((4, -Vector3.UnitX, 0.5f)));
        }

        [Test]
        public void ItWaitsAtOneCornerForTheNext()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 5);
                one.Mover.Due = 560;
                PutLowestAt(one, 200.5f);
            }, one => one.Three(1860, Vector3.One));

            Assert.That((train.Whole(200), train.Whole(LEFT_FOR), train.Text(TARGET), train.Whole(NOT_TOUCHED)),
                Is.EqualTo((9, 4, "third", NOBODY)));
            Assert.That((train.Float(TIME), train.Whole(NEXT), train.Three(1860)), Is.EqualTo((56f, 59, Vector3.Zero)));
        }

        [Test]
        public void ItWaitsBetweenTwoCornersToGoOnToTheSame()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 5);
                one.Mover.Due = 560;
                PutLowestAt(one, 250f);
            });

            Assert.That((train.Whole(LEFT_FOR), train.Float(TIME), train.Whole(NEXT)), Is.EqualTo((5, 56f, 30)));
        }

        [Test]
        public void OneThatWasCalledGoesThoughItStandsAtACorner()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 5);
                one.Mover.Due = 501;
                one.Mover.HasFired = true;
                PutLowestAt(one, 100f);
            });

            Assert.That((train.Whole(LEFT_FOR), train.Whole(NOT_TOUCHED), train.Whole(NEXT)), Is.EqualTo((5, NOBODY, 30)));
        }

        [Test]
        public void OneThatIsOffKeepsItsCornerAndHasNoTime()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 4);
                one.Mover.IsOn = false;
                PutLowestAt(one, 170f);
            }, one => one.Whole(200, 9).Next(51f));

            Assert.That((train.Whole(200), train.Whole(LEFT_FOR), train.Text(TARGET), train.Whole(NOT_TOUCHED), train.Float(TIME)),
                Is.EqualTo((8, 4, "third", 4, 0f)));
        }

        [Test]
        public void OneThatHasComeToItsEndHasNothing()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                one.Mover = new Motion();
                PutLowestAt(one, 300f);
            }, one => one.Whole(200, 9).Whole(LEFT_FOR, 4).Whole(NOT_TOUCHED, 4).Target("third").Next(51f).Three(1860, Vector3.One));

            Assert.That((train.Whole(200), train.Whole(LEFT_FOR), train.Text(TARGET), train.Whole(NOT_TOUCHED), train.Float(TIME)),
                Is.EqualTo((8, NOBODY, "", NOBODY, 0f)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ItIsHeardWhileItGoes(bool isGoing)
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 4);
                one.Mover.IsOn = isGoing;
                one.Hum = "wheels.wav";
                PutLowestAt(one, 170f);
            }, one => one.Whole(1948, 5));

            Assert.That((train.Whole(72), train.Whole(80)), Is.EqualTo((0, isGoing ? 5 + 0x6400 + (127 << 16) : 0)));
        }

        [Test]
        public void OnTheWayToACornerWithoutAWaitItHasNone() => Assert.That(
            Written((train, level) => Send(train, level, 3), one => one.Float(WAIT, 7f)).Float(WAIT), Is.Zero);

        // By that the game knows whether it is still to count as on when it is there.
        [TestCase(true, 0f)]
        [TestCase(false, -1f)]
        public void OnTheWayToItsLastCornerItStaysThereUnlessItWasCalled(bool wasCalled, float wait)
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                Send(one, level, 5);
                one.Mover.StaysOn = wasCalled;
                PutLowestAt(one, 250f);
            });

            Assert.That((train.Whole(200), train.Float(WAIT)), Is.EqualTo((9, wait)));
        }

        [Test]
        public void OneThatWasCalledToItsEndStillCountsAsOn()
        {
            UnpackedSave.SavedNumbers train = Written((one, level) =>
            {
                one.Mover = new Motion { StaysOn = true };
                PutLowestAt(one, 300f);
            });

            Assert.That((train.Whole(200), train.Whole(LEFT_FOR), train.Float(TIME)), Is.EqualTo((9, NOBODY, 0f)));
        }

        [Test]
        public void OneThatHasNotMovedStaysAsItIs() =>
            Assert.That(Written((_, __) => { }, one => one.Whole(200, 9).Whole(LEFT_FOR, 4).Next(43f).Target("any")).Bytes,
                Is.EqualTo(Old));

        private static void Send(Entity train, Level level, int corner)
        {
            train.Mover.IsOn = true;
            train.Mover.Corner = level.Find(corner);
        }

        private static void PutLowestAt(Entity train, float x) => train.PutAt(new Vector3(x + 8f, 8f, 8f), Vector3.Zero);

        private UnpackedSave.SavedNumbers Written(Action<Entity, Level> change, Action<WrittenEntity> write = null)
        {
            SavedMap map = new SavedMap().With("classname", "func_train", "target", "first")
                .With("classname", "path_corner", "targetname", "first", "target", "second", "origin", "100 0 0")
                .With("classname", "path_corner", "targetname", "second", "target", "third", "origin", "200 0 0", "wait", "2.5")
                .With("classname", "path_corner", "targetname", "third", "origin", "300 0 0");
            WrittenEntity train = new WrittenEntity(2, "func_train").At(108f, 8f, 8f).Three(1776, new Vector3(-8f, -8f, -8f)).Whole(200, 8)
                .Target("somewhere").Whole(NEXT, 9);
            write?.Invoke(train);
            WrittenSave save = new WrittenSave(map).With(
                train, new WrittenEntity(3, "path_corner").Named("first").Target("second").At(100f, 0f, 0f),
                new WrittenEntity(4, "path_corner").Named("second").Target("third").At(200f, 0f, 0f).Float(1760, 2.5f),
                new WrittenEntity(5, "path_corner").Named("third").At(300f, 0f, 0f));
            return Written(map, save, level => change(level.Find(2), level)).Entity(2);
        }
    }
}
