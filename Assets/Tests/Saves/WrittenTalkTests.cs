using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// What somebody does in a talk and after it, written. The entity 2 is asked about, and 3 is the other one, who has a block
    /// about how he walks; 4 has one with nothing in it, and 5 has none.
    /// </summary>
    internal sealed class WrittenTalkTests : WriteTestBase
    {
        private const int BITS = 8, YAW = 360, WATCHES_UNTIL = 424, HOME = 428, WITH = 432;
        private const int WAITS = 4, TALKS = 0x200, STAYS = 0x400, TURNS = 0x800, BACK = 0x1000, WATCHES = 0x200000;

        // Three that are not about a talk: he runs, and two that nobody knows. He waits for a while too.
        private const int OTHER = 8 | 0x80 | 0x20000;

        [Test]
        public void ATalkThatHasBegunWritesWhatItIsAndNothingElse()
        {
            UnpackedSave.SavedNumbers walk = Talked((one, level) => one.Talk = new TalkState
            {
                IsTalking = true, Turns = true, Stays = true, With = level.Find(3),
            });

            Assert.That((walk.Whole(BITS), walk.Whole(WITH)), Is.EqualTo((OTHER | TALKS | STAYS | TURNS, 3)));
            Assert.That(walk.Changed(Before.Entities[2].Walk), Is.EqualTo(new[] { BITS, WITH }));
        }

        [Test]
        public void AfterATalkHeLooksAfterTheOtherOneAndATurnThatIsLeftIsNone()
        {
            UnpackedSave.SavedNumbers walk = Talked((one, level) => one.Talk = new TalkState
            {
                WatchesUntil = 577, Turns = true, With = level.Find(3),
            });

            Assert.That((walk.Whole(BITS), walk.Float(WATCHES_UNTIL), walk.Whole(WITH)), Is.EqualTo((OTHER | WATCHES, (float)(577 * 0.1), 3)));
        }

        [TestCase(false, OTHER)]
        [TestCase(true, OTHER | BACK)]
        public void ATalkThatIsOverIsTakenAway(bool turnsBack, int bits)
        {
            UnpackedSave.SavedNumbers walk = Talked(
                (one, level) => one.Talk = turnsBack ? new TalkState { TurnsBack = true, Turns = true, With = one.Talk.With } : null,
                (2, OTHER | TALKS | STAYS | TURNS | WATCHES), (106, 60f), (108, 3));

            Assert.That(walk.Whole(BITS), Is.EqualTo(bits));
        }

        [Test]
        public void ATalkOfNothingIsNone()
        {
            UnpackedSave.SavedNumbers walk = Talked((one, _) => one.Talk = new TalkState { Turns = true, Stays = true }, (2, BACK));

            Assert.That(walk.Whole(BITS), Is.Zero);
        }

        // A wait that lasts, and a yaw for it. The other one is there.
        [TestCase(true, false, true, WAITS | TALKS | TURNS)]
        [TestCase(true, true, false, WAITS | TALKS | TURNS)]
        [TestCase(true, false, false, WAITS | TALKS)]
        [TestCase(false, true, true, WAITS | BACK | TURNS)]
        [TestCase(false, true, false, WAITS | BACK)]
        public void ATurnIsThatOfTheTalkOrThatOfTheWait(bool isTalking, bool turns, bool turnsTo, int bits)
        {
            UnpackedSave.SavedNumbers walk = Talked((one, level) =>
            {
                one.Talk = new TalkState { IsTalking = isTalking, Turns = turns, TurnsBack = !isTalking, With = level.Find(3) };
                one.Walk.IsRunning = false;
                one.Walk.StandsUntil = 577;
                one.Walk.TurnsTo = turnsTo ? 45f : (float?)null;
            }, (2, 0));

            Assert.That((walk.Whole(BITS), walk.Float(YAW)), Is.EqualTo((bits, turnsTo ? 45f : 0f)));
        }

        [Test]
        public void AWaitWithATurnThatHeHadBeforeTheTalkIsATurnToTheOtherOne()
        {
            UnpackedSave.SavedNumbers walk = Talked(
                (one, level) => one.Talk = new TalkState { IsTalking = true, With = level.Find(3) }, (2, WAITS | TURNS), (90, 45f), (105, 60f));

            Assert.That(walk.Whole(BITS), Is.EqualTo(WAITS | TURNS | TALKS));
        }

        [TestCase("nobody", 0)]
        [TestCase("somebody who is gone", 0)]
        [TestCase("somebody who is not in the file", 0)]
        [TestCase("4", 4)]
        [TestCase("5", 5)]
        public void NobodyIsWrittenTurningToOneWithoutABlockAboutHowHeWalks(string other, int number)
        {
            UnpackedSave.SavedNumbers walk = Talked((one, level) =>
            {
                Entity with = other == "nobody" ? null : other.Length == 1 ? level.Find(number) : Made(level, "character");
                one.Talk = new TalkState { IsTalking = true, Turns = true, With = with };
                if (other == "somebody who is gone")
                {
                    level.Remove(with);
                }
                else if (number == 0 && with != null)
                {
                    with.Look.SeenWith = level.Leader;
                }
            });

            Assert.That((walk.Whole(BITS), walk.Whole(WITH)), Is.EqualTo((OTHER | TALKS, number)));
        }

        [Test]
        public void WhenTheOtherOneHasGoneSinceNobodyIsWritten()
        {
            UnpackedSave.SavedNumbers walk = Talked((_, level) => level.Remove(level.Find(3)), (2, TALKS | TURNS), (108, 3));

            Assert.That((walk.Whole(BITS), walk.Whole(WITH)), Is.EqualTo((TALKS, 0)));
        }

        [Test]
        public void OneWhoWasMadeSinceCanBeTheOtherOneAndTalk()
        {
            var map = new SavedMap();
            UnpackedSave written = Written(map, new WrittenSave(map), level =>
            {
                Entity one = Made(level, "scavenger"), other = Made(level, "character");
                one.Talk = new TalkState { IsTalking = true, Turns = true, With = other };
                other.Talk = new TalkState { IsTalking = true, Turns = true, With = one };
            });

            Assert.That((written.Walk(2).Whole(BITS), written.Walk(2).Whole(WITH)), Is.EqualTo((TALKS | TURNS, 3)));
            Assert.That((written.Walk(3).Whole(BITS), written.Walk(3).Whole(WITH)), Is.EqualTo((TALKS | TURNS, 2)));
        }

        [Test]
        public void ATalkThatNobodyHasTouchedStaysAsItIs()
        {
            var numbers = new (int, object)[] { (2, TALKS | BACK | WATCHES | TURNS | 0x4000), (106, 0.04f), (107, -7), (108, 77) };
            Assert.That(Talked((_, __) => { }, numbers).Bytes, Is.EqualTo(Before.Entities[2].Walk));
            Assert.That(Talked((_, __) => { }, (2, STAYS | TURNS), (106, 9f), (108, 3)).Bytes, Is.EqualTo(Before.Entities[2].Walk));
        }

        [Test]
        public void WhatElseHeDoesLeavesHisTalkAlone()
        {
            UnpackedSave.SavedNumbers walk = Talked((one, _) => one.Walk.IsRunning = true, (2, TALKS | STAYS | TURNS), (106, 0.04f), (108, 3));

            Assert.That((walk.Whole(BITS), walk.Float(WATCHES_UNTIL), walk.Whole(WITH)), Is.EqualTo((8 | TALKS | STAYS | TURNS, 0.04f, 3)));
        }

        [Test]
        public void WhoseBlockIsNotInUseHasNoTalkInTheSave()
        {
            var map = new SavedMap();
            UnpackedSave written = Written(map, Four(map), level =>
            {
                level.Find(4).Talk = level.Find(5).Talk = new TalkState { IsTalking = true, With = level.Find(3) };
                level.Find(4).HomeYaw = 90f;
            });

            Assert.That((written.Walk(4).Bytes.Any(one => one != 0), written.Walk(5)), Is.EqualTo((false, (UnpackedSave.SavedNumbers)null)));
        }

        [TestCase(-45.9f, -45)]
        [TestCase(200.5f, 200)]
        public void AnotherYawToWhichHeTurnsBackIsWritten(float yaw, int whole)
        {
            UnpackedSave.SavedNumbers walk = Talked((one, _) => one.HomeYaw = yaw);

            Assert.That(walk.Whole(HOME), Is.EqualTo(whole));
            Assert.That(walk.Changed(Before.Entities[2].Walk), Is.EqualTo(new[] { HOME }));
        }

        private UnpackedSave.SavedNumbers Talked(Action<Entity, Level> change, params (int, object)[] numbers)
        {
            var map = new SavedMap();
            WrittenSave save = Four(map);
            save.Entities[2].Walks(numbers.Length > 0 ? numbers : new (int, object)[] { (2, OTHER), (90, 30f), (106, 7f), (107, 12) });
            return Written(map, save, level => change(level.Find(2), level)).Walk(2);
        }

        private static WrittenSave Four(SavedMap map) => new WrittenSave(map).With(
            new WrittenEntity(2, "character").Walks(), new WrittenEntity(3, "character").Walks(),
            new WrittenEntity(4, "member").Walks((0, 0), (1, 0)), new WrittenEntity(5, "crate"));

        private Entity Made(Level level, string name) => level.Add(
            new Dictionary<string, string> { ["classname"] = name }, Parts.Kinds.Find(name));
    }
}
