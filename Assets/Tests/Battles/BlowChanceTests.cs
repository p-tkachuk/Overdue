using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>How likely a blow lands. The attributes behind it are in <see cref="StageMembers"/>.</summary>
    public sealed class BlowChanceTests
    {
        private FighterStage stage;

        [SetUp]
        public void SetUp() => stage = new FighterStage();

        // The monster blocks 5 worse than the mean, so there are 105 and what he beats better or worse.
        [TestCase("Boots", 0.945f)]
        [TestCase("PAL", 0.855f)]
        [TestCase("Rho", 0.9f)]
        [TestCase("Democratus", 0.675f)]
        [TestCase("Stiletto", 1f)]
        public void AMembersGoesByHowHeBeats(string name, float chance) =>
            AssertChance(stage.Fighter(name, 10), stage.Monster(10), chance);

        // The monster beats 15 worse than the mean, so there are 85 and what the other blocks worse or better.
        [TestCase("Boots", 0.63f)]
        [TestCase("Democratus", 0.51f)]
        [TestCase("Stiletto", 0.45f)]
        [TestCase("Paco", 0.54f)]
        [TestCase("Rho", 0.4f)]
        public void AMonstersGoesByHowTheOtherBlocks(string name, float chance) =>
            AssertChance(stage.Monster(10), stage.Fighter(name, 10), chance);

        [TestCase(10, 30)]
        [TestCase(30, 10)]
        public void LevelsAreNothingToAMember(int his, int theirs) =>
            AssertChance(stage.Fighter("Boots", his), stage.Monster(theirs), 0.945f);

        // 0.51 at the same level.
        [TestCase(11, 10, 0.595f)]
        [TestCase(12, 10, 0.6375f)]
        [TestCase(20, 10, 0.7225f)]
        [TestCase(10, 11, 0.425f)]
        [TestCase(10, 12, 0.4f)]
        public void AMonsterAboveTheOtherHitsMore(int its, int his, float chance) =>
            AssertChance(stage.Monster(its), stage.Fighter("Democratus", his), chance);

        [Test]
        public void AMonsterIsTakenAsOneOfAnotherLevelByItsOwn()
        {
            // 0.6 * 1.05 * 0.75.
            AssertChance(stage.Monster(10), stage.Fighter("Boots", 12), 0.4725f);
        }

        [Test]
        public void OnlyTheAttributesCountAndNotTheFigures()
        {
            Fighter by = stage.Fighter("Boots", 10);
            Fighter at = stage.Monster(10);
            Put(by, "add_beat", 50f);
            Put(at, "add_block", 50f);
            Put(at, "yammer", 30f);
            AssertChance(by, at, 0.945f);
        }

        [Test]
        public void AttributesThatHeHasBesidesHisLevelsCount()
        {
            Fighter by = stage.Fighter("Boots", 10);
            Attributes his = by.Member.Attributes;
            by.Member.Attributes = new Attributes(his.Might - 10f, his.Agility - 10f, his.Wisdom + 90f);
            AssertChance(by, stage.Monster(10), 0.855f);
        }

        [Test]
        public void ThereIsALeast()
        {
            Fighter member = stage.Fighter("Boots", 10);
            member.Member.Attributes = new Attributes(0f, 0f, 0f);
            Fighter monster = stage.Monster(10);
            AssertChance(member, monster, 0.36f);
            monster.Member.Attributes = new Attributes(0f, 120f, 120f);
            AssertChance(member, monster, 0.3f);
            AssertChance(monster, stage.Fighter("Rho", 20), 0.4f);
        }

        // 0.9 * 3.05 is 2.7, and more than 2 is 2 before anything else counts.
        [TestCase("tobehit_multiplier .25", 0.5f)]
        [TestCase("tobehit_multiplier .5", 1f)]
        [TestCase("", 1f)]
        public void ThereIsAMost(string words, float chance)
        {
            Fighter by = stage.Fighter("Boots", 10);
            by.Member.Attributes = new Attributes(260f, 270f, 0f);
            AssertChance(by, words.Length == 0 ? stage.Monster(10) : stage.Monster(10, words), chance);
        }

        [TestCase("tohit_min .8", 0.8f)]
        [TestCase("tohit_min .5", 0.51f)]
        [TestCase("tohit_max .33", 0.33f)]
        [TestCase("tohit_max .6", 0.51f)]
        public void AMonstersRecordHasLimitsForIt(string words, float chance) =>
            AssertChance(stage.Monster(10, words), stage.Fighter("Democratus", 10), chance);

        [TestCase("tobehit_multiplier .5", 0.4725f)]
        [TestCase("tobehit_min .97", 0.97f)]
        [TestCase("tobehit_min .9", 0.945f)]
        [TestCase("tobehit_multiplier .5;tobehit_min .9", 0.9f)]
        [TestCase("tohit_min 1", 0.945f)]
        public void SoItHasForTheOther(string words, float chance) =>
            AssertChance(stage.Fighter("Boots", 10), stage.Monster(10, words.Split(';')), chance);

        [TestCase("", 0.5f, 0.4725f)]
        [TestCase("", 10000f, 1f)]
        [TestCase("tobehit_multiplier .5", 10000f, 1f)]
        [TestCase("tobehit_min .9", 0.5f, 0.9f)]
        public void ASkillMultipliesItBeforeTheOtherCounts(string words, float factor, float chance) =>
            Assert.That(
                stage.Blows.Chance(
                    stage.Story, stage.Fighter("Boots", 10),
                    words.Length == 0 ? stage.Monster(10) : stage.Monster(10, words), stage.Blow("", factor)),
                Is.EqualTo(chance).Within(0.0001f));

        [Test]
        public void ASkillMultipliesItAfterTheLimitsOfTheOnesOwn() =>
            Assert.That(
                stage.Blows.Chance(
                    stage.Story, stage.Monster(10, "tohit_min .8"), stage.Fighter("Democratus", 10),
                    stage.Blow("", 0.5f)),
                Is.EqualTo(0.4f).Within(0.0001f));

        [Test]
        public void AFrozenOneIsAlwaysHit()
        {
            Fighter at = stage.Monster(10, "tobehit_multiplier .5");
            Put(at, "freeze", 1f);
            Put(at, "stealth", 1f);
            AssertChance(stage.Fighter("Democratus", 10), at, 1f);
        }

        [Test]
        public void AFrozenOneHitsAsEver()
        {
            Fighter by = stage.Fighter("Boots", 10);
            Put(by, "freeze", 1f);
            Put(by, "stealth", 1f);
            AssertChance(by, stage.Monster(10), 0.945f);
        }

        [Test]
        public void OneWhoHidesIsHitHalfAsOften()
        {
            Fighter at = stage.Monster(10, "tobehit_min .97");
            Put(at, "stealth", 1f);
            AssertChance(stage.Fighter("Boots", 10), at, 0.485f);
        }

        [Test]
        public void OneInFuryNeverMissesByHisOwnFault()
        {
            Fighter by = stage.Fighter("Democratus", 10);
            Put(by, "firefury", 1f);
            AssertChance(by, stage.Monster(10), 1f);
            AssertChance(by, stage.Monster(10, "tobehit_multiplier .5"), 0.5f);
            float weak = stage.Blows.Chance(stage.Story, by, stage.Monster(10), stage.Blow("", 0.5f));
            Assert.That(weak, Is.EqualTo(1f));
        }

        [Test]
        public void OneInFuryIsAlwaysHit()
        {
            Fighter at = stage.Monster(10, "tobehit_multiplier .5");
            Put(at, "stealth", 1f);
            Put(at, "firefury", 1f);
            AssertChance(stage.Fighter("Democratus", 10), at, 1f);
        }

        [Test]
        public void AFriendFightsAsAMonsterDoes()
        {
            Fighter friend = stage.Fighters.Of(
                stage.Monster(10).Record, stage.Story.Worth, 7, FighterStage.BlockWith("friend"));
            AssertChance(friend, stage.Fighter("Democratus", 10), 0.51f);
        }

        [Test]
        public void NothingChangesWhenItIsAsked()
        {
            Fighter at = stage.Monster(10);
            Put(at, "color_stun", 1f);
            AssertChance(stage.Fighter("Boots", 10), at, 0.945f);
            Assert.That(at.Effects, Has.Count.EqualTo(1));
        }

        private void AssertChance(Fighter by, Fighter at, float chance) =>
            Assert.That(
                stage.Blows.Chance(stage.Story, by, at, stage.Blow()), Is.EqualTo(chance).Within(0.0001f));

        private static void Put(Fighter on, string effect, float amount) =>
            on.Effects.Add(new EffectOn(effect, amount, false));
    }
}
