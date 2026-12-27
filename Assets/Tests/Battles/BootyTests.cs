using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>What the beaten leave, and who gets it.</summary>
    public sealed class BootyTests
    {
        private FighterStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new FighterStage();
            stage.Story.Worth.PerMonsterShare = 133.4f;
        }

        [TestCase("", 133)]
        [TestCase("xp_shares 1.5", 200)]
        [TestCase("xp_shares 0", 0)]
        [TestCase("xp_shares 22.6", 3014)]
        public void ExperienceGoesByShares(string words, int experience)
        {
            Beat(words);
            Assert.That(stage.Battle.Booty.Experience, Is.EqualTo(experience));
        }

        [Test]
        public void EachIsCutForItself()
        {
            Beat("");
            Beat("");
            Beat("");
            Assert.That(stage.Battle.Booty.Experience, Is.EqualTo(399));
        }

        [Test]
        public void WhatIsLeftIsDrawnOnceForEach()
        {
            stage.SetDifficulty(3);
            Beat("money 30;thing Cup");
            Beat("money 5;thing Cup");
            Assert.That(stage.Drops.Difficulties, Is.EqualTo(new[] { 3.0, 3.0 }));
            Assert.That(stage.Battle.Booty.Money, Is.EqualTo(35));
            Assert.That(stage.Battle.Booty.Things.Select(one => one.Name), Is.EqualTo(new[] { "Cup", "Cup" }));
            Assert.That(stage.Drops.Given, Is.Empty);
        }

        [Test]
        public void AllOfThePartyGetTheWholeExperience()
        {
            Beat("");
            Join("Rho");
            Join("Boots").Member.Health = 0f;
            stage.Fighters.Share(stage.Story, stage.Battle, Outcome.Won);
            Assert.That(stage.Members.Gained, Is.EqualTo(new[] { "Rho 133", "Boots 133" }));
        }

        [TestCase(Outcome.Lost)]
        [TestCase(Outcome.Ended)]
        public void OnlyAVictoryGivesExperience(Outcome outcome)
        {
            Beat("money 30;thing Cup");
            Join("Rho");
            stage.Fighters.Share(stage.Story, stage.Battle, outcome);
            Assert.That(stage.Members.Gained, Is.Empty);
            Assert.That(stage.Drops.Given, Is.EqualTo(new[] { "30 Cup x2" }));
        }

        [Test]
        public void ThePartyGetsWhatEachHasLeft()
        {
            stage.Story.Party.Money = 100;
            Beat("money 30");
            Beat("thing Cup");
            stage.Fighters.Share(stage.Story, stage.Battle, Outcome.Won);
            Assert.That(stage.Drops.Given, Is.EqualTo(new[] { "30 ", "0 Cup x2" }));
            Assert.That(stage.Story.Party.Money, Is.EqualTo(130));
        }

        // Friends and enemies get none.
        private Fighter Join(string name)
        {
            Fighter fighter = stage.Fighter(name, 10);
            stage.Battle.Fighters.Add(stage.Monster(10));
            stage.Battle.Fighters.Add(stage.Fighters.Of(
                stage.Find("Marsh Rat"), stage.Story.Worth, 8, FighterStage.BlockWith("friend")));
            stage.Battle.Fighters.Add(fighter);
            return fighter;
        }

        private void Beat(string words)
        {
            GameRecord record = stage.Record(
                "Marsh Rat", RecordKind.Monster, words.Length == 0 ? new string[0] : words.Split(';'));
            Fighter beaten = stage.Fighters.Of(record, stage.Story.Worth, 7, null);
            stage.Fighters.Reward(stage.Story, stage.Battle, beaten);
        }
    }
}
