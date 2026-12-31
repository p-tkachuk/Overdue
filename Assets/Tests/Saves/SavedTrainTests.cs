using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// A train whose lowest corner is at -10 -10 -10, and three corners at 0, 100 and 200 along X. The level is at its
    /// tick 500.
    /// </summary>
    internal sealed class SavedTrainTests : SaveTestBase
    {
        private const int FIRST = 3, SECOND = 4, THIRD = 5;
        private const int LEFT_FOR = 1644, NOT_FIRED = 1680, WAIT = 1984;

        [Test]
        public void OneThatMovesGoesToTheCornerThatItLeftFor()
        {
            Motion motion = Train(At(50f).Whole(200, 1).Three(1860, new Vector3(100f, 0f, 0f)).Whole(LEFT_FOR, SECOND)
                .Whole(NOT_FIRED, SECOND).Target("third").Next(50.5f), out Level level);

            Is(motion, true, level.Find(SECOND), 0, false);
        }

        [Test]
        public void OneThatHasTouchedItsCornerHasSetOffWhatThatHas()
        {
            Motion motion = Train(At(95f).Whole(200, 1).Three(1860, new Vector3(0f, 0f, 1f)).Whole(LEFT_FOR, SECOND)
                .Target("third").Next(50.5f), out Level level);

            Is(motion, true, level.Find(SECOND), 0, true);
        }

        [Test]
        public void OneThatIsAboutToSetOutGoesToTheCornerThatItLeftFor()
        {
            Motion motion = Train(At(0f).Whole(200, 1).Whole(LEFT_FOR, SECOND).Whole(NOT_FIRED, SECOND).Target("third")
                .Next(50.1f), out Level level);

            Is(motion, true, level.Find(SECOND), 0, false);
        }

        [TestCase(100f)]
        [TestCase(100.9f)]
        public void OneThatWaitsAtACornerGoesToTheNextOne(float x)
        {
            Motion motion = Train(At(x).Whole(200, 1).Whole(LEFT_FOR, SECOND).Target("THIRD").Next(53f), out Level level);
            Is(motion, true, level.Find(THIRD), 530, false);
        }

        [Test]
        public void ANewOneWaitsForItsFirstWay()
        {
            Motion motion = Train(At(0f).Whole(200, 1).Target("second").Next(50.1f), out Level level);
            Is(motion, true, level.Find(SECOND), 501, false);
        }

        [Test]
        public void OneThatNobodyHasSetGoingStands()
        {
            Motion motion = Train(At(0f).Target("second"), out Level level);
            Is(motion, false, level.Find(SECOND), 0, false);
        }

        [TestCase(SECOND, false)]
        [TestCase(NOBODY, true)]
        public void OneThatWasStoppedOnItsWayGoesOnToTheSameCorner(int notFired, bool hasFired)
        {
            Motion motion = Train(
                At(40f).Whole(LEFT_FOR, SECOND).Whole(NOT_FIRED, notFired).Target("third"), out Level level);
            Is(motion, false, level.Find(SECOND), 0, hasFired);
        }

        [Test]
        public void OneAtTheEndOfItsWayIsOff()
        {
            Motion motion = Train(At(200f).Whole(200, 1).Whole(LEFT_FOR, THIRD), out _);
            Is(motion, false, null, 0, false);
        }

        // The game leaves its flag to one that was called to the end of its way, and takes it from every other.
        [TestCase(0, 0f, 200f, 0f, false)]
        [TestCase(1, 0f, 200f, 0f, true)]
        [TestCase(1, 100f, 150f, 0f, true)]
        [TestCase(1, 100f, 150f, -1f, false)]
        public void OneThatWasCalledToTheEndOfItsWayCountsAsOn(
            int flags, float speed, float x, float wait, bool staysOn)
        {
            Motion motion = Train(
                At(x).Whole(200, flags).Three(1860, new Vector3(speed, 0f, 0f)).Whole(LEFT_FOR, THIRD)
                    .Float(WAIT, wait).Next(speed > 0f ? 50.5f : 0f), out _);
            Assert.That((motion.IsOn, motion.StaysOn), NUnit.Framework.Is.EqualTo((speed > 0f, staysOn)));
        }

        [Test]
        public void OneThatStandsBetweenCornersAndWaitsForNothingIsOffToo()
        {
            Motion motion = Train(At(50f).Whole(200, 1).Whole(LEFT_FOR, SECOND).Target("third"), out _);
            Is(motion, false, null, 0, false);
        }

        [Test]
        public void ACornerThatThereIsNotIsNone()
        {
            Is(Train(At(50f).Whole(200, 1).Three(1860, Vector3.One).Whole(LEFT_FOR, 77).Whole(NOT_FIRED, 77), out _),
                true, null, 0, false);
            Is(Train(At(50f).Target("tenth"), out _), false, null, 0, false);
        }

        private const int NOBODY = WrittenEntity.NOBODY;

        private static WrittenEntity At(float x) => new WrittenEntity(2, "func_train").Model("*1")
            .At(x + 10f, 10f, 10f).Three(1776, new Vector3(-10f)).Three(1788, new Vector3(10f));

        private static void Is(Motion motion, bool isOn, Entity corner, long due, bool hasFired)
        {
            Assert.That(motion.IsOn, NUnit.Framework.Is.EqualTo(isOn));
            Assert.That(motion.Corner, NUnit.Framework.Is.SameAs(corner));
            Assert.That(motion.Due, NUnit.Framework.Is.EqualTo(due));
            Assert.That(motion.HasFired, NUnit.Framework.Is.EqualTo(hasFired));
        }

        private Motion Train(WrittenEntity train, out Level level)
        {
            var map = new SavedMap().With("classname", "func_train", "model", "*1", "target", "first");
            foreach (string name in new[] { "first", "second", "third" })
            {
                map.With("classname", "path_corner", "targetname", name);
            }

            level = LevelOf(
                map, train, new WrittenEntity(FIRST, "path_corner").Named("first").At(0f, 0f, 0f),
                new WrittenEntity(SECOND, "path_corner").Named("second").At(100f, 0f, 0f),
                new WrittenEntity(THIRD, "path_corner").Named("third").At(200f, 0f, 0f));
            return level.Find(2).Mover;
        }
    }
}
