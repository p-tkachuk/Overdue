using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>What effects do as they come to somebody.</summary>
    [TestFixture]
    public class PutEffectTests
    {
        [TestCase("add_hp=30", 500f, 530f, "add_hp=30")]
        [TestCase("add_hp=700", 500f, 1000f, "add_hp=700", Description = "Up to the most, and given back as it came")]
        [TestCase("add_hp=30", 1000f, 1000f, "")]
        [TestCase("add_hp=30", 0f, 0f, "", Description = "It wakes nobody")]
        [TestCase("boon=700", 500f, 1000f, "boon=700")]
        [TestCase("boon=5", 1000f, 1000f, "boon=5")]
        [TestCase("hp=120", 500f, 380f, "hp=120")]
        [TestCase("hp=700", 500f, 0f, "hp=700")]
        [TestCase("resurrect=1", 0f, 100f, "resurrect=1")]
        [TestCase("resurrect=5", 0f, 100f, "resurrect=5", Description = "Its amount says nothing")]
        [TestCase("resurrect=1", 40f, 40f, "")]
        [TestCase("resurrect=1;add_hp=30", 0f, 130f, "resurrect=1;add_hp=30")]
        [TestCase("add_hp=30;resurrect=1", 0f, 100f, "resurrect=1", Description = "One after the other")]
        [TestCase("hp=600;resurrect=1", 500f, 100f, "hp=600;resurrect=1")]
        public void HealthIsGivenAndTaken(string effects, float before, float after, string done)
        {
            var fight = new Fight();
            fight.Hero.Member.Health = before;

            Assert.That(fight.Put(fight.Hero, effects), Is.EqualTo(done));
            Assert.That(fight.Hero.Member.Health, Is.EqualTo(after));
            Assert.That(fight.Hero.Effects, Is.Empty);
        }

        [Test]
        public void ThatHeRisesAgainIsSeenToByOthers()
        {
            var fight = new Fight();
            fight.Hero.Member.Health = 0f;
            fight.Hero.HasFallen = true;

            fight.Put(fight.Hero, "resurrect=1");

            Assert.That(fight.Hero.HasFallen, Is.True);
            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheNumbersAreAskedForWhenTheyAreNeeded()
        {
            var data = new FightData { IsThere = false };
            Fighter foe = new Fight().Add(Side.Enemy);
            IFighterEffects effects = EffectsUnderTest.Make(data, new FightThings(), new FightMembers(), new Dice(1));
            data.IsThere = true;

            effects.Put(foe, Fight.Read("poison=1"), false);

            Assert.That(foe.Effects[0].Left, Is.EqualTo(6f));
            Assert.That(foe.Effects[0].UntilNext, Is.EqualTo(2f));
        }

        [Test]
        public void NrgStopsAtTheMostAndAlwaysCounts()
        {
            var fight = new Fight();

            Assert.That(fight.Put(fight.Hero, "add_nrg=25"), Is.EqualTo("add_nrg=25"));
            Assert.That(fight.Hero.Member.Nrg, Is.EqualTo(65f));
            fight.Put(fight.Hero, "add_nrg=128");
            Assert.That(fight.Hero.Member.Nrg, Is.EqualTo(100f));
            Assert.That(fight.Put(fight.Hero, "add_nrg=25"), Is.EqualTo("add_nrg=25"));
        }

        [Test]
        public void TheInvulnerableLosesNothingButItCounts()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "invulnerable=1", lasts: true);

            Assert.That(fight.Put(fight.Hero, "hp=120"), Is.EqualTo("hp=120"));
            Assert.That(fight.Hero.Member.Health, Is.EqualTo(500f));
        }

        [Test]
        public void WhatHasNoTimeCanBeOnSomebodySeveralTimes()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "add_block=17;see_hp=1", lasts: true);
            fight.Put(fight.Hero, "somethingnew=3;add_block=5");

            Assert.That(Fight.On(fight.Hero), Is.EqualTo("add_block see_hp somethingnew add_block"));
            Assert.That(fight.Hero.Effects[0].Amount, Is.EqualTo(17f));
            Assert.That(fight.Hero.Effects[3].Amount, Is.EqualTo(5f));
            Assert.That(fight.Hero.Effects[1].Lasts, Is.True);
            Assert.That(fight.Hero.Effects[2].Lasts, Is.False);
        }

        [Test]
        public void WordsForBlowsAreNeverOnAnybody()
        {
            const string WORDS = "taunt=1;sphere=512;radial=1;safe=1;safemonsters=1;party=1;color_stun_attack=2;"
                + "tohit=50;nevermiss=1;nodamage=1";
            var fight = new Fight();

            Assert.That(fight.Put(fight.Hero, WORDS), Is.EqualTo(WORDS));
            Assert.That(fight.Hero.Effects, Is.Empty);
        }

        [Test]
        public void EachWithATimeStaysAsLongAsTheDataSays()
        {
            foreach (KeyValuePair<string, float> one in FightData.TIMES)
            {
                var fight = new Fight();
                Fighter foe = fight.Add(Side.Enemy);
                fight.Put(foe, one.Key + "=3");

                Assert.That(foe.Effects[0].Name, Is.EqualTo(one.Key));
                Assert.That(foe.Effects[0].Left, Is.EqualTo(one.Value), one.Key);

                fight.Advance(one.Value);
                Assert.That(Fight.On(foe), Does.Contain(one.Key), "It goes in the call after its end");
                fight.Advance(0.125f);
                Assert.That(Fight.On(foe), Does.Not.Contain(one.Key));
            }
        }

        [TestCase(5f, false, 3f, false, 5f, false)]
        [TestCase(3f, false, 5f, false, 5f, false)]
        [TestCase(3f, true, 5f, false, 5f, true)]
        [TestCase(5f, false, 3f, true, 5f, true)]
        public void ASecondOneTakesThePlaceOfTheFirst(
            float first, bool firstLasts, float second, bool secondLasts, float amount, bool lasts)
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "poison=" + first, firstLasts);
            fight.Put(fight.Hero, "see_hp=1");
            fight.Advance(1f);

            Assert.That(fight.Put(fight.Hero, "poison=" + second, secondLasts), Is.EqualTo("poison=" + second));

            Assert.That(Fight.On(fight.Hero), Is.EqualTo("see_hp poison"));
            EffectOn poison = Fight.Find(fight.Hero, "poison");
            Assert.That(poison.Amount, Is.EqualTo(amount));
            Assert.That(poison.Lasts, Is.EqualTo(lasts));
            if (!lasts)
            {
                Assert.That(poison.Left, Is.EqualTo(6f), "Its time begins anew");
                Assert.That(poison.UntilNext, Is.EqualTo(2f));
            }
        }

        [TestCase("haste", "slow")]
        [TestCase("cure_poison", "poison")]
        [TestCase("extinguish", "burn")]
        [TestCase("unfreeze", "freeze")]
        [TestCase("unwinky", "winky")]
        [TestCase("unnuts", "nuts")]
        [TestCase("psyfree", "psyslave")]
        public void ACureTakesItsOwnStatusAway(string cure, string status)
        {
            var fight = new Fight();
            Fighter foe = fight.Add(Side.Enemy);
            fight.Put(foe, "slow=1;poison=1;burn=1;freeze=1;winky=1;nuts=1;psyslave=1;bane=1");
            int count = foe.Effects.Count;

            Assert.That(fight.Put(foe, cure + "=1"), Is.EqualTo(cure + "=1"));
            Assert.That(Fight.On(foe), Does.Not.Contain(status));
            Assert.That(foe.Effects.Count, Is.EqualTo(count - 1), "And nothing else, nor is the cure on him");
            Assert.That(fight.Put(foe, cure + "=1"), Is.Empty, "There is nothing left to take");

            fight.Put(foe, status + "=1", lasts: true);
            bool isFreeze = status == "freeze";
            Assert.That(fight.Put(foe, cure + "=1"), Is.EqualTo(isFreeze ? "unfreeze=1" : string.Empty));
            Assert.That(Fight.On(foe).Contains(status), Is.EqualTo(!isFreeze), "Only freeze goes though it lasts");
        }

        [Test]
        public void BoonIsNoCure()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "bane=1");
            fight.Put(fight.Hero, "boon=1");

            Assert.That(Fight.On(fight.Hero), Is.EqualTo("bane"));
        }

        [Test]
        public void WhoReelsAlreadyReelsOn()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "color_stun=1");
            fight.Advance(1f);
            fight.Put(fight.Hero, "color_stun=5");

            EffectOn only = Fight.Find(fight.Hero, "color_stun");
            Assert.That(only.Amount, Is.EqualTo(1f));
            Assert.That(only.Left, Is.EqualTo(10f));
        }

        [Test]
        public void AllOfANameAreTakenOff()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "invulnerable=1;see_hp=1", lasts: true);
            fight.Put(fight.Hero, "invulnerable=1");

            fight.Effects.TakeOff(fight.Hero, "invulnerable");
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("see_hp"));
            fight.Effects.TakeOff(fight.Hero, "bane");
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("see_hp"));
        }

        [TestCase("hp=20;hp=5", 25f)]
        [TestCase("slow=1", 3f)]
        [TestCase("poison=10", 20f)]
        [TestCase("freeze=1", 4f)]
        [TestCase("burn=10", 5f)]
        [TestCase("bane=1", 5f)]
        [TestCase("winky=1", 6f)]
        [TestCase("nuts=1", 7f)]
        [TestCase("psyslave=1", 8f)]
        [TestCase("hp=20;add_hp=300;boon=2;poison=10;nevermiss=1;color_stun=9;add_nrg=4", 40f)]
        [TestCase("nevermiss=1", 0f)]
        public void TheHarmOfASpell(string effects, float harm)
        {
            Assert.That(new Fight().Effects.HarmOf(Fight.Read(effects)), Is.EqualTo(harm));
        }

        [Test]
        public void NothingHasNoHarm()
        {
            Assert.That(new Fight().Effects.HarmOf(new Effect[0]), Is.Zero);
        }
    }
}
