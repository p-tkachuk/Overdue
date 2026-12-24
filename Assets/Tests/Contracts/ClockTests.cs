using NUnit.Framework;
using Overdue.Cutscenes;
using Overdue.Timing;

namespace Overdue.Tests
{
    public sealed class ClockTests
    {
        [Test]
        public void TicksComeAfterEachTenthOfASecond()
        {
            var clock = new Clock();
            int ticks = 0;
            for (int frame = 0; frame < 64; frame++)
            {
                clock.Advance(1f / 32f, false, false);
                ticks += clock.IsTick ? 1 : 0;
                Assert.That(clock.Share, Is.InRange(0f, 1f));
            }

            // Two seconds. The twentieth tick is a hair away, as a float has no exact 0.1.
            Assert.That(ticks, Is.EqualTo(19));
            Assert.That(clock.Now, Is.EqualTo(2.0));
        }

        [Test]
        public void ALongFrameIsOneTickAndNotMore()
        {
            var clock = new Clock();

            clock.Advance(5f, false, false);

            Assert.That(clock.IsTick, Is.True);
            Assert.That(clock.Seconds, Is.EqualTo(Clock.TICK));
            Assert.That(clock.RealSeconds, Is.EqualTo(5f));
            Assert.That(clock.Share, Is.EqualTo(0f));
        }

        [Test]
        public void TimeCanStandStillForAllOrForABattle()
        {
            var clock = new Clock();
            clock.Advance(0.05f, true, false);
            Assert.That((clock.Seconds, clock.BattleSeconds, clock.RealSeconds), Is.EqualTo((0f, 0f, 0.05f)));
            Assert.That((clock.IsTick, clock.Now), Is.EqualTo((false, 0.0)));

            clock.Advance(0.05f, false, true);
            Assert.That((clock.Seconds, clock.BattleSeconds), Is.EqualTo((0.05f, 0f)));

            clock.Rate = 0.5f;
            clock.Advance(0.05f, false, false);
            Assert.That((clock.Seconds, clock.BattleSeconds), Is.EqualTo((0.025f, 0.025f)));
        }

        [Test]
        public void ACutscenesStepIsOneTick() => Assert.That(CutsceneLimits.TICK, Is.EqualTo(Clock.TICK));
    }
}
