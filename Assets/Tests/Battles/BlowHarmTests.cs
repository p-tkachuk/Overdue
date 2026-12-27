using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// How much a blow that lands does. The numbers here are the least; the dice add up to 15 percent, which the tests
    /// take off again.
    /// </summary>
    public sealed class BlowHarmTests
    {
        private const int SEED = 5;

        // What Boots does at level 10, whose might is 10 above the mean.
        private const float BOOTS = 228.1f;

        private FighterStage stage;
        private Dice mirror;

        [SetUp]
        public void SetUp()
        {
            stage = new FighterStage(SEED);
            mirror = new Dice(SEED);
        }

        [TestCase("Boots", 228.1f)]
        [TestCase("PAL", 145.15f)]
        [TestCase("Paco", 311.05f)]
        public void AMembersGoesByHisMight(string name, float harm) =>
            AssertHarm(stage.Fighter(name, 10), stage.Monster(10), harm);

        [TestCase(1, 15.18f)]
        [TestCase(5, 99.57f)]
        [TestCase(40, 1100f)]
        public void AMembersGoesByHisLevelAlone(int level, float harm)
        {
            AssertHarm(stage.Fighter("Boots", level), stage.Monster(10), harm);
            AssertHarm(stage.Fighter("Boots", level), stage.Monster(level + 20), harm);
        }

        // 0.9 for its might; at 10 against 10 that is of 105.33.
        [TestCase(10, 10, 94.793f)]
        [TestCase(12, 10, 145.74f)]
        [TestCase(8, 10, 55.747f)]
        [TestCase(40, 40, 720f)]
        [TestCase(40, 1, 1062.44f)]
        public void AMonstersGoesByBothLevels(int its, int his, float harm) =>
            AssertHarm(stage.Monster(its), stage.Fighter("Boots", his), harm);

        // The story is at 20, where the third rating begins and the second one ends.
        [TestCase("Rod 1", 0.2f)]
        [TestCase("Rod 2", 0.4f)]
        [TestCase("Rod 3", 1f)]
        [TestCase("Rod 4", 1.6f)]
        [TestCase("Rod 7", 3.4f)]
        [TestCase("Plain Rod", 1f)]
        [TestCase("Bent Rod", 1f)]
        [TestCase("Cell", 1f)]
        public void AWeaponIsGoodForItsPartOfTheStory(string weapon, float factor) =>
            AssertHarm(Armed(weapon), stage.Monster(10), BOOTS * factor);

        [TestCase(1f, "Rod 1", 1f)]
        [TestCase(1f, "Rod 7", 4f)]
        [TestCase(19.9f, "Rod 2", 1f)]
        [TestCase(70.5f, "Rod 6", 1f)]
        [TestCase(60f, "Rod 7", 1f)]
        [TestCase(70f, "Rod 6", 0.4f)]
        [TestCase(71f, "Rod 6", 1f)]
        public void TheStorysLevelMakesTheWeapon(float master, string weapon, float factor)
        {
            stage.Story.Worth.Master = master;
            AssertHarm(Armed(weapon), stage.Monster(10), BOOTS * factor);
        }

        [Test]
        public void TheWeaponIsFoundBesidesOtherGear()
        {
            Member member = stage.Member("Boots", 10);
            member.Worn.Add(new Thing("Cell"));
            member.Worn.Add(new Thing("Rod 4"));
            AssertHarm(stage.Fighters.Of(member, 1), stage.Monster(10), BOOTS * 1.6f);
        }

        // What is above 0.7 is multiplied, but it is a tenth more at least, and 4 at most.
        [TestCase(null, 2f, 1.3f)]
        [TestCase("Rod 4", 2f, 2.5f)]
        [TestCase("Rod 7", 2f, 4f)]
        [TestCase("Rod 2", 2f, 0.44f)]
        [TestCase("Rod 1", 2f, 0.22f)]
        [TestCase("Rod 4", 1.01f, 1.76f)]
        public void SomeGearMakesAWeaponBetter(string weapon, float amount, float factor)
        {
            Fighter by = weapon == null ? stage.Fighter("Boots", 10) : Armed(weapon);
            Put(by, "damage_factor", amount);
            AssertHarm(by, stage.Monster(10), BOOTS * factor);
        }

        [Test]
        public void ButNeverMoreThanTheMost()
        {
            stage.Story.Worth.Master = 1f;
            Fighter by = Armed("Rod 7");
            Put(by, "damage_factor", 1.01f);
            AssertHarm(by, stage.Monster(10), BOOTS * 4f);
        }

        [Test]
        public void ItCountsForAnybody()
        {
            Fighter by = stage.Monster(10);
            Put(by, "damage_factor", 1.5f);
            AssertHarm(by, stage.Fighter("Boots", 10), 94.793f * 1.15f);
        }

        [Test]
        public void AMonstersRecordHasAFactor()
        {
            AssertHarm(stage.Monster(10, "dmg_multiplier 2.55"), stage.Fighter("Boots", 10), 241.72f);
            AssertHarm(stage.Fighter("Boots", 10), stage.Monster(10, "dmg_multiplier 2.55"), BOOTS);
        }

        [Test]
        public void AMonsterCanBeHurtMoreOrLess()
        {
            AssertHarm(stage.Fighter("Boots", 10), stage.Monster(10, "hurt_beat .25"), BOOTS / 4f);
            AssertHarm(stage.Monster(10, "hurt_beat .25"), stage.Fighter("Boots", 10), 94.793f);
        }

        [TestCase(0, 1f, 1f)]
        [TestCase(1, 2f, 0.5f)]
        [TestCase(2, 1f, 1f)]
        [TestCase(3, 0.8f, 1.2f)]
        public void TheDifficultyIsForThePartyOrAgainstIt(int difficulty, float party, float others)
        {
            stage.SetDifficulty(difficulty);
            Fighter member = stage.Fighter("Boots", 10);
            Fighter monster = stage.Monster(10);
            Fighter friend = stage.Fighters.Of(
                monster.Record, stage.Story.Worth, 7, FighterStage.BlockWith("friend"));
            AssertHarm(member, monster, BOOTS * party);
            AssertHarm(monster, member, 94.793f * others);
            AssertHarm(friend, monster, 94.793f * others);
            Assert.That(stage.Blows.FactorOf(stage.Story, member), Is.EqualTo(party));
            Assert.That(stage.Blows.FactorOf(stage.Story, monster), Is.EqualTo(others));
            Assert.That(stage.Blows.FactorOf(stage.Story, friend), Is.EqualTo(others));
        }

        [Test]
        public void ASkillHasAFactor() =>
            AssertHarm(stage.Fighter("Boots", 10), stage.Monster(10), BOOTS * 1.33f, stage.Blow("burn=1", 1f, 1.33f));

        [TestCase("firefury", 1.5f)]
        [TestCase("add_beefiness", 1.34f)]
        [TestCase("fatimascreen", 1f)]
        [TestCase("color_stun", 1f)]
        [TestCase("remove_beefiness", 1f)]
        public void WhatIsOnHimMakesHimStronger(string effect, float factor)
        {
            Fighter by = stage.Fighter("Boots", 10);
            Put(by, effect, 34f);
            AssertHarm(by, stage.Monster(10), BOOTS * factor);
        }

        [TestCase("firefury", 1f)]
        [TestCase("add_beefiness", 1f)]
        [TestCase("fatimascreen", 0.5f)]
        [TestCase("color_stun", 2f)]
        [TestCase("damage_factor", 1f)]
        public void WhatIsOnTheOtherProtectsOrExposesHim(string effect, float factor)
        {
            Fighter at = stage.Monster(10);
            Put(at, effect, 34f);
            AssertHarm(stage.Fighter("Boots", 10), at, BOOTS * factor);
        }

        [Test]
        public void OfTwoAlikeTheFirstCounts()
        {
            Fighter by = stage.Fighter("Boots", 10);
            Put(by, "add_beefiness", 17f);
            Put(by, "add_beefiness", 34f);
            Put(by, "firefury", 1f);
            Put(by, "firefury", 1f);
            AssertHarm(by, stage.Monster(10), BOOTS * 1.17f * 1.5f);
        }

        [Test]
        public void EverythingCountsTogether()
        {
            stage.SetDifficulty(1);
            Fighter by = Armed("Rod 4");
            Put(by, "firefury", 1f);
            Fighter at = stage.Monster(10, "hurt_beat 1.5");
            Put(at, "fatimascreen", 1f);
            AssertHarm(by, at, BOOTS * 1.6f * 2f * 1.5f * 1.5f * 0.5f * 4f, stage.Blow("", 1f, 4f));
        }

        [Test]
        public void TheEffectsOfTheBlowItselfDoNotCount()
        {
            Fighter at = stage.Monster(10);
            AssertHarm(stage.Fighter("Boots", 10), at, BOOTS, stage.Blow("color_stun=1;nodamage=1;taunt=1"));
            Assert.That(at.Effects, Is.Empty);
        }

        [TestCase(1000f, 1000f, 300f, 700f)]
        [TestCase(200f, 1000f, 199.5f, 0.5f)]
        [TestCase(200f, 1000f, 200f, 0f)]
        [TestCase(200f, 1000f, 900f, 0f)]
        [TestCase(200f, 1000f, 0f, 200f)]
        [TestCase(1500f, 1000f, 0f, 1000f)]
        [TestCase(1500f, 1000f, 100f, 1000f)]
        public void HealthStaysWithinItsLimits(float health, float most, float harm, float left)
        {
            Fighter who = stage.Monster(10);
            (who.Member.Health, who.Member.MostHealth) = (health, most);
            stage.Blows.Hurt(who, harm);
            Assert.That((who.Member.Health, who.Member.MostHealth), Is.EqualTo((left, most)));
        }

        private Fighter Armed(string weapon)
        {
            Member member = stage.Member("Boots", 10);
            member.Worn.Add(new Thing(weapon));
            return stage.Fighters.Of(member, 1);
        }

        private void AssertHarm(Fighter by, Fighter at, float least, Blow blow = null)
        {
            float harm = stage.Blows.Damage(stage.Story, by, at, blow ?? stage.Blow());
            Assert.That(harm / (1f + 0.15f * mirror.Share()), Is.EqualTo(least).Within(least * 0.0005f));
        }

        private static void Put(Fighter on, string effect, float amount) =>
            on.Effects.Add(new EffectOn(effect, amount, false));
    }
}
