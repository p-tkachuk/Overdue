using System;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// One thing of a talk alone is another one than in the file: the entity 2 talks with 3, or looks after him.
    /// </summary>
    internal sealed class WrittenTalkAloneTests : WriteTestBase
    {
        private const int BITS = 8, WATCHES_UNTIL = 424, WITH = 432;
        private const int WAITS = 4, TALKS = 0x200, STAYS = 0x400, TURNS = 0x800, BACK = 0x1000, WATCHES = 0x200000;

        [TestCase(TALKS, true, TALKS | TURNS)]
        [TestCase(TALKS | TURNS, false, TALKS)]
        public void ThatHeTurnsIsWritten(int before, bool turns, int bits) =>
            AssertBits(before, talk => talk.Turns = turns, bits);

        [TestCase(TALKS, true, TALKS | STAYS)]
        [TestCase(TALKS | STAYS, false, TALKS)]
        public void ThatHeStaysIsWritten(int before, bool stays, int bits) =>
            AssertBits(before, talk => talk.Stays = stays, bits);

        [TestCase(WATCHES, true, WATCHES | BACK)]
        [TestCase(WATCHES | BACK, false, WATCHES)]
        public void ThatHeTurnsBackIsWritten(int before, bool turnsBack, int bits) =>
            AssertBits(before, talk => talk.TurnsBack = turnsBack, bits);

        [Test]
        public void AnotherTimeIsWritten()
        {
            UnpackedSave.SavedNumbers walk = Talked(who => who.Talk.WatchesUntil = 577, WATCHES);

            Assert.That(walk.Float(WATCHES_UNTIL), Is.EqualTo((float)(577 * 0.1)));
            Assert.That(walk.Changed(Before.Entities[2].Walk), Is.EqualTo(new[] { WATCHES_UNTIL }));
        }

        // The wait was over before the level was saved, so its yaw is no turn to the other one.
        [Test]
        public void AWaitThatIsOverIsNoTurn()
        {
            UnpackedSave.SavedNumbers walk = Talked(
                who =>
                {
                    who.Walk.StandsUntil = 1;
                    who.Walk.TurnsTo = 45f;
                    who.Talk.Stays = true;
                }, TALKS);

            Assert.That(walk.Whole(BITS) & ~WAITS, Is.EqualTo(TALKS | STAYS));
        }

        private void AssertBits(int before, Action<TalkState> change, int bits)
        {
            UnpackedSave.SavedNumbers walk = Talked(who => change(who.Talk), before);

            Assert.That((walk.Whole(BITS), walk.Whole(WITH)), Is.EqualTo((bits, 3)));
            Assert.That(walk.Changed(Before.Entities[2].Walk), Is.EqualTo(new[] { BITS }));
        }

        private UnpackedSave.SavedNumbers Talked(Action<Entity> change, int bits)
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(2, "character").Walks((2, bits), (106, 60f), (108, 3)),
                new WrittenEntity(3, "character").Walks());
            return Written(map, save, level => change(level.Find(2))).Walk(2);
        }
    }
}
