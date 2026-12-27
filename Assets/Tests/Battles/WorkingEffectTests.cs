using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>
    /// What effects do as time goes by. In the made-up data they work every 2 seconds; poison stays 6 and does twice
    /// its amount, burn stays 8 and does half of it.
    /// </summary>
    [TestFixture]
    public class WorkingEffectTests
    {
        [TestCase(0.125f)]
        [TestCase(0.1f)]
        [TestCase(1f / 60f)]
        [TestCase(0.017f)]
        [TestCase(0.07f)]
        [TestCase(0.3f)]
        [TestCase(1f)]
        public void PoisonWorksAsOftenAsItsTimeHolds(float step)
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=10");

            Assert.That(Fight.Text(fight.Advance(12f, step)), Is.EqualTo("poison20 poison20 poison20"));
            Assert.That(fight.Hero.Member.Health, Is.EqualTo(440f).Within(0.01f));
            Assert.That(fight.Hero.Effects, Is.Empty);
        }

        [Test]
        public void ItWorksForTheFirstTimeAfterAWholeWait()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=10");

            Assert.That(fight.Advance(1.875f), Is.Empty);
            Assert.That(Fight.Text(fight.Advance(0.25f)), Is.EqualTo("poison20"));
            Assert.That(fight.Advance(1.75f), Is.Empty);
            Assert.That(Fight.Text(fight.Advance(0.25f)), Is.EqualTo("poison20"));
        }

        [Test]
        public void ItIsStillOnHimAsItsLastWorkingIsShown()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "burn=10");

            Assert.That(fight.Advance(8f).Count, Is.EqualTo(4));
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("burn"));
            Assert.That(fight.Advance(0.125f), Is.Empty);
            Assert.That(fight.Hero.Effects, Is.Empty);
        }

        [Test]
        public void TheHarmIsTakenWholeAndShownCutOff()
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            fight.Put(foe, "burn=5.5");
            EffectTick tick = fight.Advance(2f).Single();

            Assert.That(tick.On, Is.SameAs(foe));
            Assert.That(tick.Effect, Is.EqualTo("burn"));
            Assert.That(tick.Damage, Is.EqualTo(2));
            Assert.That(foe.Member.Health, Is.EqualTo(497.25f));
        }

        [Test]
        public void AsGoodAsNoHarmIsNotShownAndHoldsNobodyUp()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=0");
            Fighter foe = fight.Add(Side.Enemy);
            fight.Put(foe, "poison=1;burn=1");

            Assert.That(Fight.Text(fight.Advance(2f)), Is.EqualTo("poison2 burn0"), "But half a point is shown");
        }

        [Test]
        public void NothingProtectsFromWhatIsOnHimAlready()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=10");
            fight.Put(fight.Hero, "invulnerable=1;prot_physical=1;prot_poison=1;myssphere=1", lasts: true);
            fight.Hero.Member.Shields = 5;

            Assert.That(Fight.Text(fight.Advance(2f)), Is.EqualTo("poison20"));
            Assert.That(fight.Hero.Member.Health, Is.EqualTo(480f));
            Assert.That(fight.Hero.Member.Shields, Is.EqualTo(5));
        }

        [Test]
        public void WhatLastsNeitherWorksNorGoes()
        {
            const string ALL = "slow=1;poison=1;burn=1;bane=1;nuts=1;myssphere=1";
            var fight = new Fight();
            fight.Put(fight.Hero, ALL, lasts: true);

            Assert.That(fight.Advance(40f), Is.Empty);
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("slow poison burn bane nuts myssphere"));
            Assert.That(fight.Hero.Member.Health, Is.EqualTo(500f));
        }

        [Test]
        public void WhoDiesOfItIsRidOfWhatPasses()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "slow=1;see_hp=1", lasts: true);
            fight.Put(fight.Hero, "poison=300;stealth=1;burn=300;invulnerable=1");

            Assert.That(Fight.Text(fight.Advance(2f)), Is.EqualTo("poison600"), "The burn does nothing to a dead one");
            Assert.That(fight.Hero.Member.Health, Is.Zero);
            Assert.That(fight.Hero.HasFallen, Is.False, "Others see to that");
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("slow see_hp poison stealth burn invulnerable"), "Not yet");
            Assert.That(fight.Advance(0.125f), Is.Empty);
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("slow see_hp invulnerable"));
        }

        [Test]
        public void WhoIsStruckDeadIsRidOfItToo()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=10");
            fight.Advance(1.9375f, 0.0625f);
            fight.Hero.Member.Health = 0f;

            Assert.That(fight.Advance(4f), Is.Empty);
            Assert.That(fight.Hero.Effects, Is.Empty);
        }

        [Test]
        public void TheyAreShownOneFighterAfterTheOther()
        {
            var fight = new Fight();
            Fighter[] all = { fight.Add(Side.Enemy), fight.Add(Side.Party), fight.Add(Side.Enemy) };
            foreach (Fighter one in all)
            {
                fight.Put(one, "poison=10;burn=10");
            }

            fight.Advance(1.875f);
            var seen = new List<string>();
            for (int at = 0; at < 4; at++)
            {
                List<EffectTick> ticks = fight.Advance(0.125f);
                Assert.That(ticks.All(tick => tick.On == ticks[0].On));
                seen.Add(Fight.Text(ticks) + " " + (ticks.Count > 0 ? ticks[0].On.Number : -1));
            }

            Assert.That(seen, Is.EqualTo(new[] { "poison20 burn5 0", "poison20 burn5 1", "poison20 burn5 2", " -1" }));
            foreach (Fighter one in all)
            {
                Assert.That(one.Member.Health, Is.EqualTo(475f));
            }

            // Nothing is lost by waiting, to the very end.
            fight.Advance(20f);
            foreach (Fighter one in all)
            {
                Assert.That(one.Member.Health, Is.EqualTo(500f - 3 * 20f - 4 * 5f));
                Assert.That(one.Effects, Is.Empty);
            }
        }

        [Test]
        public void WhoWaitsIsNotRidOfAnythingYet()
        {
            var fight = new Fight();
            Fighter first = fight.Add(Side.Enemy);
            Fighter second = fight.Add(Side.Enemy);
            fight.Put(second, "slow=1");
            fight.Advance(1.125f);
            fight.Put(first, "poison=10");

            Assert.That(fight.Advance(1.875f), Is.Empty);
            Assert.That(Fight.Text(fight.Advance(0.125f)), Is.EqualTo("poison20"), "Now the slow would go");
            Assert.That(Fight.On(second), Is.EqualTo("slow"));
            fight.Advance(0.125f);
            Assert.That(second.Effects, Is.Empty);
        }

        [Test]
        public void TheTimeOfWhoWaitsGoesByAllTheSame()
        {
            var fight = new Fight();
            fight.Put(fight.Add(Side.Enemy), "poison=10");
            Fighter second = fight.Add(Side.Enemy);
            fight.Put(second, "burn=10;stealth=1");
            float before = Fight.Find(second, "stealth").Left;

            Assert.That(Fight.Text(fight.Advance(2f, 1f)), Is.EqualTo("poison20"));
            Assert.That(Fight.Find(second, "stealth").Left, Is.EqualTo(before - 2f));
            Assert.That(Fight.Find(second, "burn").Left, Is.EqualTo(6f));
            Assert.That(Fight.Text(fight.Advance(1f, 1f)), Is.EqualTo("burn5"));
            Assert.That(Fight.Text(fight.Advance(1f, 1f)), Is.EqualTo("poison20"));
            Assert.That(Fight.Text(fight.Advance(1f, 1f)), Is.EqualTo("burn5"), "Due with the poison, shown after it");
        }

        [Test]
        public void WhatTheListHasAlreadyHoldsNobodyUp()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=10");
            var ticks = new List<EffectTick> { new EffectTick(fight.Hero, "burn", 3) };
            for (int at = 0; at < 2; at++)
            {
                fight.Effects.Advance(fight.Battle, 1f, ticks);
            }

            Assert.That(Fight.Text(ticks), Is.EqualTo("burn3 poison20"));
        }
    }
}
