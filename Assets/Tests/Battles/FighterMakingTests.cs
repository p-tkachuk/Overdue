using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What becomes of a record as somebody goes into a battle.</summary>
    public sealed class FighterMakingTests
    {
        private FighterStage stage;

        [SetUp]
        public void SetUp() => stage = new FighterStage();

        [Test]
        public void AMemberFightsWithHisOwnRecord()
        {
            Member member = stage.Member("Rho", 10);
            Fighter fighter = stage.Fighters.Of(member, 41);
            Assert.That(fighter.Member, Is.SameAs(member));
            Assert.That(fighter.Record, Is.SameAs(stage.Find("Rho")));
            Assert.That((fighter.Side, fighter.Number, fighter.Block), Is.EqualTo((Side.Party, 41, (Block)null)));
        }

        [Test]
        public void NobodyIsMadeOfAMemberWhomTheDataDoesNotHave() =>
            Assert.That(stage.Fighters.Of(new Member("Somebody"), 1), Is.Null);

        [Test]
        public void WhatAMembersGearDoesIsOnHimForGood()
        {
            stage.Record("Ring", RecordKind.Object, "effect add_block=17;prot_slow=1");
            stage.Record("Belt", RecordKind.Object, "effect add_beefiness=34");
            Member member = stage.Member("Rho", 10);
            member.Worn.Add(new Thing("Ring"));
            member.Worn.Add(new Thing("Belt"));
            Fighter fighter = stage.Fighters.Of(member, 1);
            Assert.That(OnHim(fighter), Is.EqualTo("add_block=17 prot_slow=1 add_beefiness=34"));
            Assert.That(fighter.Effects.All(one => one.Lasts));
        }

        [Test]
        public void AMonsterHasWhatItsRecordPutsOnIt()
        {
            Fighter fighter = stage.Monster(10, "effect prot_burn=1;prot_mind=1");
            Assert.That(OnHim(fighter), Is.EqualTo("prot_burn=1 prot_mind=1"));
            Assert.That(fighter.Effects.All(one => one.Lasts));
        }

        [TestCase("friend", Side.Friend)]
        [TestCase("message", Side.Enemy)]
        public void TheBlockSaysWhoIsAFriend(string word, Side side)
        {
            Block block = FighterStage.BlockWith(word);
            Fighter fighter = stage.Fighters.Of(
                stage.Record("Marsh Rat", RecordKind.Monster), stage.Story.Worth, 7, block);
            Assert.That((fighter.Side, fighter.Number, fighter.Block), Is.EqualTo((side, 7, block)));
        }

        [Test]
        public void WhoComesLaterIsAnEnemyWithARecordOfHisOwn()
        {
            GameRecord record = stage.Record("Marsh Rat", RecordKind.Monster);
            Fighter one = stage.Fighters.Of(record, stage.Story.Worth, 7, null);
            Fighter other = stage.Fighters.Of(record, stage.Story.Worth, 8, null);
            Assert.That((one.Side, one.Record, one.Member.Name), Is.EqualTo((Side.Enemy, record, "Marsh Rat")));
            Assert.That(other.Member, Is.Not.SameAs(one.Member));
        }

        [TestCase(20f, "", 20)]
        [TestCase(21.25f, "", 21)]
        [TestCase(20f, "level_adjust 3", 23)]
        [TestCase(21.9f, "level_adjust -8", 13)]
        [TestCase(5f, "level_adjust -8", 1)]
        [TestCase(60f, "level_adjust 60", 99)]
        [TestCase(20f, "level 3", 3)]
        [TestCase(20f, "level 3;level_adjust 1", 21)]
        public void AMonstersLevelGoesByTheStorys(float master, string words, int level)
        {
            stage.Story.Worth.Master = master;
            Member member = Make(words).Member;
            Assert.That(member.Level, Is.EqualTo(level));
            Assert.That(member.Attributes, Is.EqualTo(stage.Members.AttributesAt("Marsh Rat", level)));
        }

        // At level 20 a monster has 0.1 + 0.9 * 19 / 39 = 0.53846 of 2,000.
        [TestCase(1f, 10f)]
        [TestCase(20f, 1076f)]
        [TestCase(30f, 2307f)]
        [TestCase(99f, 23379f)]
        public void AMonstersHealthGrowsWithItsLevel(float master, float health)
        {
            stage.Story.Worth.Master = master;
            Member member = Make("").Member;
            Assert.That(member.MostHealth, Is.EqualTo(health).Within(1.01f));
            Assert.That(member.Health, Is.EqualTo(member.MostHealth));
        }

        [TestCase(20f, "hp_multiplier 1.83", 1969f)]
        [TestCase(14f, "hp_multiplier 45.5", 25480f)]
        [TestCase(27f, "hp_multiplier 45.5", 85995f)]
        [TestCase(66f, "hp_multiplier 45.5", 480480f)]
        [TestCase(20f, "hp_multiplier 1.83;level_adjust 10", 4221f)]
        [TestCase(20f, "hp_multiplier .0001", 1f)]
        public void AMultiplierChangesTheHealth(float master, string words, float health)
        {
            stage.Story.Worth.Master = master;
            Member member = Make(words).Member;
            Assert.That(member.MostHealth, Is.EqualTo(health).Within(Math.Min(2f, health / 100f)));
            Assert.That(member.MostHealth % 1f, Is.Zero);
            Assert.That(member.Health, Is.EqualTo(member.MostHealth));
        }

        // What a blow of the party does at the story's level, whatever the monster's own is.
        [TestCase(20f, "hp_boss_hits 9", 4173.55f)]
        [TestCase(20f, "hp_boss_hits 9;level_adjust 15", 4173.55f)]
        [TestCase(7.2f, "hp_boss_hits 38", 5339.92f)]
        [TestCase(21.25f, "hp_boss_hits 4.77", 2369.95f)]
        [TestCase(40f, "hp_boss_hits 38", 38000f)]
        public void ABossTakesSoManyBlows(float master, string words, float health)
        {
            stage.Story.Worth.Master = master;
            Assert.That(Make(words).Member.MostHealth, Is.EqualTo(health).Within(health * 0.002f));
        }

        [Test]
        public void TheBarsShowWhatIsThere()
        {
            Member member = stage.Member("Rho", 10);
            (member.Health, member.Nrg, member.MostNrg) = (640f, 30f, 50f);
            Fighter fighter = stage.Fighters.Of(member, 1);
            Assert.That((fighter.ToldHealth, fighter.ToldNrg), Is.EqualTo((640f, 30f)));
            Fighter monster = stage.Monster(30);
            Assert.That(monster.ToldHealth, Is.EqualTo(monster.Member.Health));
        }

        private Fighter Make(string words) => stage.Fighters.Of(
            stage.Record("Marsh Rat", RecordKind.Monster, words.Length == 0 ? new string[0] : words.Split(';')),
            stage.Story.Worth, 7, null);

        private static string OnHim(Fighter fighter) =>
            string.Join(" ", fighter.Effects.Select(one => $"{one.Name}={one.Amount}"));
    }
}
