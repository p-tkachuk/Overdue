using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What somebody does who walks. The table of corners has the entities 6 (not used), 4, 3 and 5; 4 has a wait.</summary>
    internal sealed class WrittenWalkTests : WriteTestBase
    {
        private const int BITS = 8, DOES = 12, CORNER = 16, IS_ON_WAY = 328, PLACE_OF_CORNER = 344, YAW = 360, REACH = 368, PLACE = 372;
        private const int UNTIL = 420;

        // Every bit that is written, and two that are not. A dialog has him with one of these.
        private const int ALL = 4 | 8 | 0x100 | 0x800 | 0x2000 | 0x8000 | 0x10000 | 0x400000, OTHER = 0xC0;

        private static readonly Vector3 THERE = new Vector3(5f, 6f, 7f), OF_THREE = new Vector3(30f, 0f, 0f),
            OF_FOUR = new Vector3(40f, 0f, 0f);

        [Test]
        public void HeGoesToACornerOfHisPath()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) => one.Corner = level.Find(3));

            Assert.That((walk.Whole(BITS), walk.Whole(DOES), walk.Whole(CORNER), walk.Three(PLACE_OF_CORNER), walk.Byte(IS_ON_WAY)),
                Is.EqualTo((OTHER, 1, 2, OF_THREE, 0)));
        }

        [Test]
        public void ACornerWithAWaitHasABit()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) => one.Corner = level.Find(4));

            Assert.That((walk.Whole(BITS), walk.Whole(CORNER)), Is.EqualTo((OTHER | 0x2000, 1)));
        }

        [Test]
        public void AWaitOfNothingIsNone()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) => one.Corner = level.Find(5));

            Assert.That((walk.Whole(BITS), walk.Whole(CORNER)), Is.EqualTo((OTHER, 3)));
        }

        [TestCase(null)]
        [TestCase(6)]
        public void WithoutACornerThatTheTableHasHeFollowsNoPath(int? corner)
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) =>
            {
                one.Corner = corner == null ? null : level.Find(corner.Value);
                one.IsOnWay = true;
                one.TurnsBackTo = 9f;
            }, (2, OTHER), (3, 1), (4, 1));

            Assert.That((walk.Whole(BITS), walk.Whole(DOES), walk.Byte(IS_ON_WAY), walk.Float(YAW)), Is.EqualTo((OTHER, 0, 0, 0f)));
        }

        [Test]
        public void HeRunsOnAWayRoundWhatLiesBetweenAndTurnsBack()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) =>
            {
                one.Corner = level.Find(3);
                one.IsRunning = one.IsOnWay = true;
                one.TurnsBackTo = 45f;
            });

            Assert.That((walk.Whole(BITS), walk.Byte(IS_ON_WAY), walk.Float(YAW)), Is.EqualTo((OTHER | 8 | 0x400000 | 0x8000, 1, 45f)));
        }

        [TestCase(null, 4)]
        [TestCase(120f, 0x804)]
        public void HeWaitsAndMayTurn(float? turnsTo, int bits)
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.StandsUntil = 577;
                one.TurnsTo = turnsTo;
            });

            Assert.That((walk.Whole(BITS), walk.Float(UNTIL), walk.Float(YAW)),
                Is.EqualTo((OTHER | bits, (float)(577 * 0.1), turnsTo ?? 0f)));
        }

        [Test]
        public void AWaitThatIsOverIsNone()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.StandsUntil = 500;
                one.TurnsTo = 9f;
                one.IsRunning = true;
            }, (2, 0x804), (105, 60f));

            Assert.That((walk.Whole(BITS), walk.Float(UNTIL), walk.Float(YAW)), Is.EqualTo((8, 60f, 0f)));
        }

        [Test]
        public void AWaitThatHasRunOutSinceChangesNothing()
        {
            var map = new SavedMap().With("classname", "character");
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(2, "character").Walks((2, 0x804), (90, 30f), (105, 50.5f)));

            UnpackedSave written = Written(map, save, level => level.Ticks = 505);

            Assert.That(written.Walk(2).Bytes, Is.EqualTo(save.Entities[2].Walk));
        }

        [TestCase(true, 2)]
        [TestCase(false, 1)]
        public void WhoFollowsTheLeaderHasNoPathInTheSave(bool isLeader, int does)
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) =>
            {
                one.Corner = level.Find(3);
                one.Follows = isLeader ? level.Leader : level.Find(6);
            });

            Assert.That(walk.Whole(DOES), Is.EqualTo(does));
        }

        [TestCase(false, null, 0x2100, 0f)]
        [TestCase(true, 80f, 0xA100, 80f)]
        [TestCase(true, null, 0xA100, 15f)]
        public void HeIsSentToAPlace(bool isExact, float? yaw, int bits, float wanted)
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
                one.Errand = new Errand { Place = THERE, Reach = 20f, IsExact = isExact, Yaw = yaw });

            Assert.That((walk.Whole(BITS), walk.Whole(DOES), walk.Float(REACH), walk.Three(PLACE), walk.Float(YAW)),
                Is.EqualTo((OTHER | bits, 0, 20f, THERE, wanted)));
        }

        [Test]
        public void AnErrandOnAWayThatWasFoundTurnsAtItsEnd()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.Errand = new Errand { Place = THERE, IsRunning = true };
                one.IsOnWay = true;
            });

            Assert.That((walk.Whole(BITS), walk.Byte(IS_ON_WAY), walk.Float(YAW)), Is.EqualTo((OTHER | 8 | 0x400000, 1, 15f)));
        }

        [Test]
        public void WhoIsThereAndHasNoYawKeepsHisOwn()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) => one.Errand = new Errand { Place = THERE, IsThere = true },
                (2, OTHER), (90, 200f));

            Assert.That((walk.Whole(BITS), walk.Float(YAW)), Is.EqualTo((OTHER | 0x8000, 15f)));
        }

        [Test]
        public void WhoIsThereOnlyTurns()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.Errand = new Errand { Place = THERE, IsThere = true, IsExact = true, Yaw = 70f };
                one.IsOnWay = true;
            });

            Assert.That((walk.Whole(BITS), walk.Byte(IS_ON_WAY), walk.Float(YAW)), Is.EqualTo((OTHER | 0x8000, 0, 70f)));
        }

        [Test]
        public void WhoIsSentFromHisPathGoesOnAlongItLater()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) =>
            {
                one.Corner = level.Find(4);
                one.IsOnWay = true;
                one.TurnsBackTo = 9f;
                one.Errand = new Errand { Place = THERE, IsExact = true, Yaw = 70f };
            });

            Assert.That((walk.Whole(BITS), walk.Whole(DOES), walk.Whole(CORNER), walk.Three(PLACE_OF_CORNER), walk.Byte(IS_ON_WAY),
                walk.Float(YAW)),
                Is.EqualTo((OTHER | 0xA100, 1, 1, OF_FOUR, 0, 70f)));
        }

        // A 0 would say nothing.
        [Test]
        public void ToTurnToZeroIsWrittenAsAFullTurn()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.StandsUntil = 577;
                one.TurnsTo = 0f;
            });

            Assert.That((walk.Whole(BITS), walk.Float(YAW)), Is.EqualTo((OTHER | 0x804, 360f)));
        }

        [TestCase(true, 70f, 0x8000, 70f)]
        [TestCase(true, null, 0x8000, 15f)]
        [TestCase(false, null, 0x800, 33f)]
        public void TheYawForTheEndOfAnErrandComesBeforeThatOfTheWait(bool isExact, float? yaw, int bits, float wanted)
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.StandsUntil = 577;
                one.TurnsTo = 33f;
                one.Errand = new Errand { Place = THERE, IsExact = isExact, Yaw = yaw };
            });

            Assert.That((walk.Whole(BITS), walk.Float(YAW)), Is.EqualTo((OTHER | 4 | 0x2100 | bits, wanted)));
        }

        [Test]
        public void TheYawToWhichHeTurnsBackComesBeforeThatOfTheWait()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) =>
            {
                one.Corner = level.Find(3);
                one.StandsUntil = 577;
                one.TurnsTo = 33f;
                one.TurnsBackTo = 45f;
            });

            Assert.That((walk.Whole(BITS), walk.Float(YAW)), Is.EqualTo((OTHER | 4 | 0x8000, 45f)));
        }

        [Test]
        public void ToGoAfterSomebodyIsNoErrandInASave()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, level) => one.Errand = new Errand { Place = THERE, After = level.Leader },
                (2, 0x100), (93, 9f));

            Assert.That((walk.Whole(BITS), walk.Three(PLACE)), Is.EqualTo((0, new Vector3(9f, 0f, 0f))));
        }

        [Test]
        public void WhatHeDidBeforeLeavesNothingBehind()
        {
            UnpackedSave.SavedNumbers walk = Walks((one, _) =>
            {
                one.Corner = null;
                one.Errand = null;
                one.StandsUntil = 0;
                one.IsRunning = one.IsOnWay = false;
            }, (2, ALL & ~0x10000 | OTHER), (3, 1), (4, 1), (82, 0x101), (105, 60f));

            Assert.That((walk.Whole(BITS), walk.Whole(DOES), walk.Whole(IS_ON_WAY)), Is.EqualTo((OTHER, 0, 0x100)));
        }

        [Test]
        public void WhoGoesOnAsHeDidStaysAsHeIs() =>
            Assert.That(Walks((one, _) => one.Refused = 3, (2, 0x402004), (3, 1), (4, 1), (82, 5), (105, 60f),
            (86, 1f)).Bytes, Is.EqualTo(Before.Entities[2].Walk));

        [Test]
        public void ABlockThatBeginsWithNothingStaysAsItIs() =>
            Assert.That(Walks((one, level) => one.Corner = level.Find(3), (0, 0)).Bytes, Is.EqualTo(Before.Entities[2].Walk));

        // How somebody with the number 2 walks, whose yaw is 15.
        private UnpackedSave.SavedNumbers Walks(Action<WalkState, Level> change, params (int At, object Value)[] numbers)
        {
            SavedMap map = new SavedMap().With("classname", "character")
                .With("classname", "path_corner", "targetname", "a", "origin", "30 0 0")
                .With("classname", "path_corner", "targetname", "b", "origin", "40 0 0", "wait", "3")
                .With("classname", "path_corner", "targetname", "c", "wait", "0");
            WrittenSave save = new WrittenSave(map).WithUnusedCorner(6).WithCorners(4, 3, 5).With(
                new WrittenEntity(2, "character").Three(136, new Vector3(0f, 15f, 0f))
                    .Walks(numbers.Length > 0 ? numbers : new (int, object)[] { (2, OTHER) }),
                new WrittenEntity(3, "path_corner").Named("a").At(30f, 0f, 0f),
                new WrittenEntity(4, "path_corner").Named("b").At(40f, 0f, 0f).Float(1760, 3f),
                new WrittenEntity(5, "path_corner").Named("c"), new WrittenEntity(6, "crate"));
            return Written(map, save, level => change(level.Find(2).Walk, level)).Walk(2);
        }
    }
}
