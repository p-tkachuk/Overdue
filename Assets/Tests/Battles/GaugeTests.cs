using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>How gauges, health and bouge fill as time goes by.</summary>
    [TestFixture]
    public class GaugeTests
    {
        private const float NEAR = 1e-3f;

        [TestCase(0f, 2f, 0.25f)]
        [TestCase(60f, 2f, 0.4f)]
        [TestCase(300f, 1f, 0.5f)]
        [TestCase(0f, 9f, 1f)]
        public void ItFillsInEightSecondsAndFasterWithSpeed(float speed, float seconds, float gauge)
        {
            var fight = new Fight();
            Fighter one = fight.Add(Side.Enemy, speed);
            one.Gauge = 0f;
            fight.Advance(seconds);

            Assert.That(one.Gauge, Is.EqualTo(gauge).Within(NEAR));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(100)]
        [TestCase(144)]
        [TestCase(240)]
        public void ItIsWholeInItsTimeHoweverManyFramesFillIt(int framesInSecond)
        {
            const int SECONDS = 4;
            var fight = new Fight();
            Fighter one = fight.Add(Side.Enemy, speed: 100f);
            one.Gauge = 0f;
            int frames = SECONDS * framesInSecond;
            for (int frame = 1; frame < frames; frame++)
            {
                fight.Advance(1f / framesInSecond, 1f / framesInSecond);
            }

            Assert.That(one.Gauge, Is.LessThan(1f));
            fight.Advance(1f / framesInSecond, 1f / framesInSecond);
            Assert.That(one.Gauge, Is.EqualTo(1f));
        }

        [Test]
        public void BonusesAndEffectsCountForSpeed()
        {
            var fight = new Fight();
            fight.Hero.Gauge = 0f;
            fight.Hero.Member.BodyBonus = 20;
            fight.Put(fight.Hero, "add_beatspeed=30;remove_beatspeed=10");
            fight.Advance(2f);

            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.5f).Within(NEAR));
        }

        [TestCase("slow=1", 0.6f)]
        [TestCase("color_stun=1", 0.5f)]
        [TestCase("slow=1;color_stun=1", 0.5f)]
        [TestCase("freeze=1", 0f)]
        [TestCase("haste=1;bane=0;poison=1", 0.64f, Description = "What sets it back does so once")]
        public void EffectsHoldItBack(string effects, float gauge)
        {
            var fight = new Fight();
            fight.Put(fight.Hero, effects, lasts: true);
            fight.Advance(1f);

            Assert.That(fight.Hero.Gauge, Is.EqualTo(gauge).Within(NEAR));
        }

        [Test]
        public void WhoIsThawedBeginsWithAnEmptyGauge()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "freeze=1");
            fight.Effects.MakeReady(fight.Hero);
            fight.Advance(1f);
            Assert.That(fight.Hero.Gauge, Is.Zero);

            fight.Put(fight.Hero, "unfreeze=1");
            fight.Advance(1f);
            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.2f).Within(NEAR));
        }

        [TestCase("winky=1", 1f, 1f / 64f)]
        [TestCase("winky=1;slow=1", 0.5f, 1f / 64f)]
        [TestCase("winky=1", 1f, 1f / 8f)]
        public void WinkyMakesItGoInJerks(string effects, float part, float step)
        {
            var fight = new Fight();
            fight.Put(fight.Hero, effects, lasts: true);
            // Whatever has been spoilt is made good, so that the Speed is 60.
            fight.Effects.TakeOff(fight.Hero, "remove_beatspeed");
            float usual = part * 1.6f / 8f;

            // Ten times up and down.
            fight.Hero.Gauge = 0f;
            var speeds = new List<float>();
            float seconds = 0f;
            while (seconds < 3.1416f)
            {
                float before = fight.Hero.Gauge;
                fight.Advance(step, step);
                speeds.Add((fight.Hero.Gauge - before) / step / usual);
                seconds += step;
            }

            Assert.That(speeds.Min(), Is.GreaterThan(-0.01f));
            Assert.That(speeds.Max(), Is.LessThan(2.01f));
            Assert.That(speeds.Average(), Is.EqualTo(1f).Within(0.1f));
            if (step < 0.1f)
            {
                Assert.That(speeds.Min(), Is.LessThan(0.1f));
                Assert.That(speeds.Max(), Is.GreaterThan(1.9f));
                int turns = Enumerable.Range(1, speeds.Count - 1).Count(at => speeds[at - 1] < 1f && speeds[at] >= 1f);
                Assert.That(turns, Is.InRange(9, 11));
            }
        }

        [Test]
        public void TheTimeOfTheDeadCountsWhenTheyAreBack()
        {
            var fight = new Fight();
            Fighter dead = fight.Add(Side.Party, health: 0f);
            (dead.Gauge, dead.SecondsDead) = (0f, 0.5f);
            fight.Put(dead, "regenerate=10", lasts: true);
            fight.Advance(1f);

            Assert.That((dead.Gauge, dead.Member.Health, dead.Member.Bouge), Is.EqualTo((0f, 0f, 10f)));
            Assert.That(dead.SecondsDead, Is.EqualTo(1.5f).Within(NEAR));

            fight.Put(dead, "resurrect=1");
            Assert.That(dead.SecondsDead, Is.EqualTo(1.5f).Within(NEAR), "Not before the next call");
            fight.Advance(0.5f, 0.5f);
            Assert.That(dead.SecondsDead, Is.Zero);
            Assert.That(dead.Gauge, Is.EqualTo(0.4f).Within(NEAR));
            Assert.That(dead.Member.Health, Is.EqualTo(120f).Within(0.01f));
            Assert.That(dead.Member.Bouge, Is.EqualTo(10f + 2f * 1.92f).Within(NEAR));

            fight.Advance(0.5f);
            Assert.That(dead.Gauge, Is.EqualTo(0.5f).Within(NEAR), "They count once");
        }

        [Test]
        public void NoneOfItCountsForOneWhoIsFrozen()
        {
            var fight = new Fight();
            Fighter dead = fight.Add(Side.Party, health: 0f);
            fight.Put(dead, "regenerate=10;freeze=1", lasts: true);
            fight.Advance(1f);
            Assert.That(dead.Gauge, Is.EqualTo(0.5f), "The gauge of a dead one stays");

            fight.Put(dead, "resurrect=1");
            fight.Advance(0.125f);
            Assert.That((dead.Gauge, dead.SecondsDead), Is.EqualTo((0f, 0f)));
            Assert.That((dead.Member.Health, dead.Member.Bouge), Is.EqualTo((100f, 10f)));
        }

        [TestCase("regenerate=5;regenerate=10", 500f, 530f)]
        [TestCase("regenerate=5;color_stun=1;slow=1", 500f, 510f)]
        [TestCase("regenerate=5;freeze=1", 500f, 500f)]
        [TestCase("regenerate=5", 995f, 1000f)]
        public void HealthComesBack(string effects, float before, float after)
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy, health: before);
            fight.Put(foe, effects, lasts: true);
            fight.Advance(2f);

            Assert.That(foe.Member.Health, Is.EqualTo(after).Within(0.01f));
        }

        [Test]
        public void TheBarsFollowWhileHealthComesBack()
        {
            var fight = new Fight();
            Fighter other = fight.Add(Side.Enemy);
            fight.Hero.Member.Health = 700f;
            fight.Advance(1f);
            Assert.That(other.ToldHealth, Is.Zero, "Nobody has told them yet");

            Fighter dead = fight.Add(Side.Party, health: 0f);
            fight.Put(dead, "regenerate=8", lasts: true);
            fight.Advance(1f);
            Assert.That(other.ToldHealth, Is.Zero, "The dead do not count");

            fight.Put(fight.Hero, "regenerate=8", lasts: true);
            fight.Put(other, "poison=100");
            fight.Advance(2f);
            Assert.That(fight.Hero.ToldHealth, Is.EqualTo(716f).Within(0.01f));
            Assert.That(other.ToldHealth, Is.EqualTo(500f), "The harm of the poison has still to be shown");
        }

        [Test]
        public void TheyFollowForOneWhoIsFrozenToo()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "regenerate=8;freeze=1", lasts: true);
            fight.Advance(0.125f);

            Assert.That(fight.Hero.ToldHealth, Is.EqualTo(500f));
        }

        [TestCase("see_hp=1", 1, 1.632f)]
        [TestCase("see_hp=1", 10, 1.92f)]
        [TestCase("add_bouge=40;add_bouge=10", 10, 2.88f)]
        [TestCase("color_stun=1;slow=1", 10, 1.92f)]
        [TestCase("freeze=1", 10, 0f)]
        public void BougeFills(string effects, int level, float inSecond)
        {
            var fight = new Fight();
            fight.Hero.Member.Level = level;
            fight.Put(fight.Hero, effects, lasts: true);
            fight.Advance(4f);
            Assert.That(fight.Hero.Member.Bouge, Is.EqualTo(10f + 4f * inSecond).Within(NEAR));

            fight.Hero.Member.Bouge = 199.9f;
            fight.Advance(1f);
            Assert.That(fight.Hero.Member.Bouge, Is.EqualTo(inSecond > 0f ? 200f : 199.9f));
        }

        [TestCase(500f, 200f)]
        [TestCase(200f, 200f)]
        [TestCase(150f, 150f)]
        public void NobodyHasMoreBougeThanHeCan(float given, float left)
        {
            var fight = new Fight();
            Fighter dead = fight.Add(Side.Party, health: 0f);
            fight.Hero.Member.Bouge = dead.Member.Bouge = given;

            fight.Effects.LimitBouge(fight.Battle);

            Assert.That(fight.Hero.Member.Bouge, Is.EqualTo(left));
            Assert.That(dead.Member.Bouge, Is.EqualTo(given), "The dead wait until they are back");
        }

        [Test]
        public void WhoHasNoSkillHasNoBouge()
        {
            var fight = new Fight();
            (fight.Hero.Member.Bouge, fight.Hero.Member.MostBouge) = (100f, 0f);

            fight.Effects.LimitBouge(fight.Battle);

            Assert.That(fight.Hero.Member.Bouge, Is.Zero);
        }

        [Test]
        public void WhatFillsGoesByWhatIsOnHimAsTheCallBegins()
        {
            var fight = new Fight();
            fight.Hero.Gauge = 0f;
            fight.Put(fight.Hero, "slow=1");
            fight.Advance(4f, 1f);

            Assert.That(fight.Hero.Effects, Is.Empty);
            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.4f).Within(NEAR));
        }

        [TestCase("see_hp=1", 0f, 1f)]
        [TestCase("slow=1", 0f, 0.8f)]
        [TestCase("slow=1", 0.5f, 1f)]
        [TestCase("color_stun=1", 0f, 0f)]
        [TestCase("slow=1;winky=0", 0f, 0.8f)]
        public void AnotherTurnComesByEightSecondsAtOnce(string effects, float before, float after)
        {
            var fight = new Fight();
            fight.Put(fight.Hero, effects, lasts: true);
            fight.Effects.TakeOff(fight.Hero, "remove_beatspeed");
            fight.Hero.Gauge = before;

            fight.Effects.GoAgain(fight.Hero);

            Assert.That(fight.Hero.Gauge, Is.EqualTo(after).Within(NEAR));
            Assert.That(fight.Hero.Member.Bouge, Is.EqualTo(10f + 8f * 1.92f).Within(NEAR));
        }

        [Test]
        public void WhoIsMadeReadyIsReady()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "slow=1;color_stun=1");
            fight.Effects.MakeReady(fight.Hero);

            Assert.That(fight.Hero.Gauge, Is.EqualTo(1f));
        }
    }
}
