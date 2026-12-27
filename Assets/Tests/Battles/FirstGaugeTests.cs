using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>The gauges and the bouge with which a battle begins, and those of who comes later.</summary>
    [TestFixture]
    public class FirstGaugeTests
    {
        private const float NEAR = 1e-5f;

        // Whole gauges in eight seconds for the Speed of 60 that everybody has.
        private const float SPEED = 1.6f;

        // What comes in a second for the level of 10 that everybody has.
        private const float BOUGE = 1.92f;
        private const float NEAR_BOUGE = 1e-3f;

        [Test]
        public void ThePartyBeginsAheadAndTheLastOfTheOthersGetsMore()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var fight = new Fight(seed);
                Fighter foe = fight.Add(Side.Enemy);
                Fighter friend = fight.Add(Side.Friend);
                Fighter last = fight.Add(Side.Enemy);
                Fighter leader = fight.Add(Side.Party);
                Fighter second = fight.Add(Side.Party, speed: 0f);

                fight.Effects.Begin(fight.Battle, Surprise.None);

                Dice twin = fight.Twin;
                Assert.That(leader.Gauge, Is.EqualTo(Ahead(twin, SPEED)).Within(NEAR), "The party's come first");
                Assert.That(second.Gauge, Is.EqualTo(Ahead(twin, 1f)).Within(NEAR));
                Assert.That(foe.Gauge, Is.EqualTo(twin.Share()).Within(NEAR));
                Assert.That(friend.Gauge, Is.EqualTo(twin.Share()).Within(NEAR));
                float share = twin.Share();
                Assert.That(last.Gauge, Is.EqualTo(Math.Min(1f, share + 0.33f * SPEED * twin.Share())).Within(NEAR));
            }
        }

        [Test]
        public void SlowGearCountsFromTheBeginning()
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            fight.Put(fight.Hero, "slow", lasts: true);
            fight.Put(foe, "slow", lasts: true);

            fight.Effects.Begin(fight.Battle, Surprise.None);

            Assert.That(fight.Hero.Gauge, Is.EqualTo(Ahead(fight.Twin, SPEED / 2)).Within(NEAR));
            float share = fight.Twin.Share();
            float gauge = Math.Min(1f, share + 0.33f * SPEED / 2 * fight.Twin.Share());
            Assert.That(foe.Gauge, Is.EqualTo(gauge).Within(NEAR));
        }

        [Test]
        public void AnAmbushSurprisesTheFirstOfTheParty()
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            Fighter leader = fight.Add(Side.Party);
            Fighter second = fight.Add(Side.Party);
            fight.Put(leader, "start_bouge=40", lasts: true);

            fight.Effects.Begin(fight.Battle, Surprise.ByEnemies);

            Assert.That(leader.Gauge, Is.Zero);
            Assert.That(leader.Member.Bouge, Is.EqualTo(80f), "Only what the gear gives");
            Assert.That(second.Gauge, Is.EqualTo(Ahead(fight.Twin, SPEED)).Within(NEAR), "No dice for the leader");
            float share = fight.Twin.Share();
            Assert.That(foe.Gauge, Is.EqualTo(Math.Min(1f, share + 0.33f * SPEED * fight.Twin.Share())).Within(NEAR));
        }

        [TestCase("see_hp=1", 0.95f)]
        [TestCase("slow=1", 0.8f)]
        public void WhenThePartySurprisesItsFirstIsAsGoodAsReady(string gear, float gauge)
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            Fighter leader = fight.Add(Side.Party);
            Fighter second = fight.Add(Side.Party);
            fight.Put(leader, gear, lasts: true);

            fight.Effects.Begin(fight.Battle, Surprise.ByParty);

            Assert.That(leader.Gauge, Is.EqualTo(gauge).Within(NEAR));
            Assert.That(leader.Member.Bouge, Is.EqualTo(8f * BOUGE).Within(NEAR_BOUGE));
            Assert.That(second.Gauge, Is.EqualTo(Ahead(fight.Twin, SPEED)).Within(NEAR), "No dice for the leader");
            float share = fight.Twin.Share();
            Assert.That(foe.Gauge, Is.EqualTo(Math.Min(1f, share + 0.33f * SPEED * fight.Twin.Share())).Within(NEAR));
        }

        [TestCase("see_hp=1", 0f)]
        [TestCase("start_bouge=10;start_bouge=15", 50f)]
        [TestCase("start_bouge=70;start_bouge=50", 200f)]
        public void BougeBeginsWithWhatGearGivesAndTheHeadStart(string gear, float bouge)
        {
            var fight = new Fight();
            fight.Put(fight.Hero, gear, lasts: true);

            fight.Effects.Begin(fight.Battle, Surprise.None);

            float ahead = 8f * (0.3f + 0.5f * fight.Twin.Share()) * BOUGE;
            Assert.That(fight.Hero.Member.Bouge, Is.EqualTo(Math.Min(200f, bouge + ahead)).Within(NEAR_BOUGE));
        }

        [Test]
        public void TheHeadStartIsGoodForHealthAndAllThatIsOnHimCounts()
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            fight.Put(fight.Hero, "regenerate=10;add_bouge=50;slow=1", lasts: true);
            fight.Put(foe, "regenerate=100", lasts: true);

            fight.Effects.Begin(fight.Battle, Surprise.None);

            float seconds = 8f * (0.3f + 0.5f * fight.Twin.Share());
            Assert.That(fight.Hero.Gauge, Is.EqualTo(seconds / 8f * SPEED / 2).Within(NEAR));
            Assert.That(fight.Hero.Member.Health, Is.EqualTo(500f + 10f * seconds).Within(0.01f));
            Assert.That(fight.Hero.Member.Bouge, Is.EqualTo(1.5f * BOUGE * seconds).Within(NEAR_BOUGE));
            fight.Twin.Share();
            Assert.That(foe.Member.Health, Is.EqualTo(500f + 100f * 8f * 0.33f * fight.Twin.Share()).Within(0.01f));
        }

        [TestCase(Side.Enemy)]
        [TestCase(Side.Friend)]
        public void WhenOneOfTheOthersComesLaterAllAreThrownAnew(Side side)
        {
            var fight = new Fight();
            Fighter hero = fight.Hero;
            Fighter first = fight.Add(Side.Enemy);
            Fighter dead = fight.Add(Side.Enemy, health: 0f);
            Fighter newcomer = fight.Add(side);
            Fighter friend = fight.Add(Side.Friend);
            hero.Gauge = 1f;

            fight.Effects.Join(fight.Battle, newcomer);

            Assert.That(hero.Gauge, Is.EqualTo(1f));
            Assert.That(hero.Member.Bouge, Is.EqualTo(10f));
            Assert.That(dead.Gauge, Is.EqualTo(0.5f));
            Assert.That(first.Gauge, Is.EqualTo(fight.Twin.Share()).Within(NEAR));
            float share = fight.Twin.Share();
            Assert.That(friend.Gauge, Is.EqualTo(fight.Twin.Share()).Within(NEAR));
            float gauge = Math.Min(1f, share + 0.33f * SPEED * fight.Twin.Share());
            Assert.That(newcomer.Gauge, Is.EqualTo(gauge).Within(NEAR));
        }

        [Test]
        public void WhenOneOfThePartyComesLaterNobodyIsReady()
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            Fighter ready = fight.Add(Side.Party);
            Fighter behind = fight.Add(Side.Party);
            Fighter newcomer = fight.Add(Side.Party);
            Fighter last = fight.Add(Side.Enemy);
            ready.Gauge = 1f;
            fight.Put(newcomer, "start_bouge=10", lasts: true);

            fight.Effects.Join(fight.Battle, newcomer);

            float ahead = 0.3f + 0.5f * fight.Twin.Share();
            Assert.That(newcomer.Gauge, Is.EqualTo(Math.Min(0.95f, SPEED * ahead)).Within(NEAR));
            Assert.That(newcomer.Member.Bouge, Is.EqualTo(20f + 8f * ahead * BOUGE).Within(NEAR_BOUGE));
            Assert.That(ready.Gauge, Is.EqualTo(0.95f));
            Assert.That(behind.Gauge, Is.EqualTo(0.5f));
            Assert.That(ready.Member.Bouge, Is.EqualTo(10f));
            Assert.That(foe.Gauge, Is.EqualTo(fight.Twin.Share()).Within(NEAR));
            Assert.That(last.Gauge, Is.EqualTo(fight.Twin.Share()).Within(NEAR), "And nothing on top for anybody");
        }

        [Test]
        public void ItGoesWithoutEnemies()
        {
            var fight = new Fight();
            Fighter hero = fight.Hero;

            fight.Effects.Begin(fight.Battle, Surprise.None);
            fight.Effects.Join(fight.Battle, hero);
            fight.Twin.Share();

            Assert.That(hero.Gauge, Is.EqualTo(Ahead(fight.Twin, SPEED)).Within(NEAR));
        }

        private static float Ahead(Dice twin, float speed) => Math.Min(0.95f, (0.3f + 0.5f * twin.Share()) * speed);
    }
}
