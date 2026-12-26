using System;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// The player does not move the leader while he talks. The entity 1 leads, 2 follows him, and 3 is who they talk with.
    /// </summary>
    internal sealed class WrittenTalkOfLeaderTests : WriteTestBase
    {
        private const int BITS = 8, STATE = 208, LEADS = 1708;
        private const int PLAYED = 0x40, TALKS = 0x200, HELD = 0x8000;

        // Bits that nobody knows.
        private const int OTHER = 0x80000, OTHER_STATE = 0x10002;

        [Test]
        public void ThePlayerDoesNotMoveHimWhileHeTalks()
        {
            UnpackedSave written = Led(false, level => level.Leader.Talk = Talk(level));

            Assert.That(Of(written, 1), Is.EqualTo((OTHER | TALKS, OTHER_STATE | HELD)));
        }

        [Test]
        public void AfterItThePlayerMovesHimAgain()
        {
            UnpackedSave written = Led(true, level => level.Leader.Talk = null);

            Assert.That(Of(written, 1), Is.EqualTo((OTHER | PLAYED, OTHER_STATE)));
        }

        [Test]
        public void WhatIsAnotherInHisTalkOrInHisWayDoesNotLetHimGo()
        {
            UnpackedSave written = Led(true, level =>
            {
                level.Leader.Talk.With = level.Find(2);
                level.Leader.Walk.IsRunning = true;
            });

            Assert.That(Of(written, 1), Is.EqualTo((OTHER | TALKS | 8, OTHER_STATE | HELD)));
        }

        [Test]
        public void WhoTalksAndLeadsSinceIsHeldAndWhoLedIsNot()
        {
            UnpackedSave written = Led(true, level =>
            {
                level.Leader = level.Find(2);
                level.Leader.Talk = Talk(level);
            });

            Assert.That((Of(written, 1), written.Entity(1).Whole(LEADS)), Is.EqualTo(((OTHER | TALKS, OTHER_STATE), 0)));
            Assert.That((Of(written, 2), written.Entity(2).Whole(LEADS)), Is.EqualTo(((OTHER | TALKS, OTHER_STATE | HELD), 1)));
        }

        [Test]
        public void WhoTalkedAsAnotherOneAndLeadsNowIsMovedOnceHeTalksNoMore()
        {
            UnpackedSave written = Led(false, level =>
            {
                level.Leader = level.Find(3);
                level.Leader.Talk = null;
            });

            Assert.That(Of(written, 3), Is.EqualTo((PLAYED, 0)));
        }

        [Test]
        public void ThatHeIsHeldForSomethingElseStays()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Leader.Whole(STATE, HELD).Walks((2, OTHER));

            UnpackedSave written = Written(map, save, level => level.Leader.Walk.IsRunning = true);

            Assert.That(Of(written, 1), Is.EqualTo((OTHER | 8, HELD)));
        }

        private static TalkState Talk(Level level) => new TalkState { IsTalking = true, With = level.Find(3) };

        private static (int, int) Of(UnpackedSave written, int number) =>
            (written.Walk(number).Whole(BITS), written.Entity(number).Whole(STATE));

        // The entity 3 talks, and the leader with him if it is asked for.
        private UnpackedSave Led(bool talks, Action<Level> change)
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(2, "member").Whole(STATE, OTHER_STATE).Walks((2, OTHER)),
                new WrittenEntity(3, "character").Walks((2, TALKS), (108, 1)));
            save.Leader.Whole(STATE, OTHER_STATE | (talks ? HELD : 0)).Walks((2, OTHER | (talks ? TALKS : PLAYED)), (108, 3));
            return Written(map, save, change);
        }
    }
}
