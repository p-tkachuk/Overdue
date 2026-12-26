using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// Who talks in a save, looks after somebody or turns back. The level is at its tick 500, and the entity 3 is the other one.
    /// </summary>
    internal sealed class SavedTalkTests : SaveTestBase
    {
        private const int BITS = 2, YAW = 90, WAITS_UNTIL = 105, WATCHES_UNTIL = 106, HOME = 107, WITH = 108;
        private const int WAITS = 4, TALKS = 0x200, STAYS = 0x400, TURNS = 0x800, BACK = 0x1000, WATCHES = 0x200000;

        [TestCase(TALKS, "talks")]
        [TestCase(TALKS | TURNS, "talks turns")]
        [TestCase(TALKS | STAYS, "talks stays")]
        [TestCase(BACK, "back")]
        [TestCase(BACK | TURNS, "back")]
        [TestCase(WATCHES, "until 623")]
        [TestCase(TURNS, null)]
        [TestCase(STAYS, null)]
        [TestCase(WAITS, null)]
        public void WhatHeDoesInATalkAndAfterIt(int bits, string does)
        {
            Entity one = Talker(out Level level, (BITS, bits | 0x40), (WATCHES_UNTIL, 62.3f), (WAITS_UNTIL, 9f), (WITH, 3));

            Assert.That(Does(one.Talk), Is.EqualTo(does));
            Assert.That(one.Talk?.With, Is.SameAs(does == null ? null : level.Find(3)));
            Assert.That(one.Driver, Is.EqualTo(Driver.Nobody));
        }

        [TestCase(0f)]
        [TestCase(-3f)]
        public void WhoLooksAfterSomebodyHasATickInWhichThatEnds(float until) =>
            Assert.That(Talker(out _, (BITS, WATCHES), (WATCHES_UNTIL, until)).Talk.WatchesUntil, Is.EqualTo(1));

        [TestCase(0)]
        [TestCase(77)]
        public void TheOtherOneCanBeNobody(int with)
        {
            TalkState talk = Talker(out _, (BITS, TALKS), (WITH, with)).Talk;

            Assert.That((talk.IsTalking, talk.With), Is.EqualTo((true, (Entity)null)));
        }

        [TestCase(WAITS | TURNS, 135f, null)]
        [TestCase(WAITS | TURNS | BACK, 135f, "back")]
        [TestCase(WAITS | TURNS | TALKS, null, "talks turns")]
        public void ATurnIsThatOfTheTalkWhileHeTalksAndElseThatOfTheWait(int bits, float? turnsTo, string does)
        {
            Entity one = Talker(out _, (BITS, bits), (YAW, 135f), (WAITS_UNTIL, 53.5f), (WITH, 3));

            Assert.That((one.Walk.StandsUntil, one.Walk.TurnsTo, Does(one.Talk)), Is.EqualTo((535L, turnsTo, does)));
        }

        [Test]
        public void HeHasTheYawToWhichHeTurnsBack() =>
            Assert.That(Talker(out _, (HOME, -120)).HomeYaw, Is.EqualTo(-120f));

        [Test]
        public void AScavengerTalksTooThoughNobodyKnowsHowHeWalks()
        {
            Entity one = OnlyMade(new WrittenEntity(2, "scavenger").Walks((BITS, TALKS), (HOME, 30), (WITH, 1)));

            Assert.That((one.Walk, Does(one.Talk), one.Talk.With.Number, one.HomeYaw), Is.EqualTo(((WalkState)null, "talks", 1, 30f)));
        }

        [Test]
        public void WhoseBlockIsNotInUseHasNoTalkAndTheYawThatHeHas()
        {
            var place = new Vector3(0f, 45.7f, 0f);
            Entity one = OnlyMade(new WrittenEntity(2, "member").Three(136, place).Walks((0, 0), (BITS, TALKS), (HOME, 30), (WITH, 1)));

            Assert.That((one.Talk, one.HomeYaw), Is.EqualTo(((TalkState)null, 45f)));
            Assert.That(OnlyMade(new WrittenEntity(2, "member").Three(136, place)).HomeYaw, Is.EqualTo(45f));
        }

        private Entity Talker(out Level level, params (int, object)[] numbers)
        {
            level = LevelOf(new SavedMap(), new WrittenEntity(2, "character").Walks(numbers), new WrittenEntity(3, "crate"));
            return level.Find(2);
        }

        private static string Does(TalkState talk) => talk == null ? null
            : ((talk.IsTalking ? "talks " : "") + (talk.Turns ? "turns " : "") + (talk.Stays ? "stays " : "")
                + (talk.TurnsBack ? "back " : "") + (talk.WatchesUntil != 0 ? "until " + talk.WatchesUntil : "")).Trim();
    }
}
