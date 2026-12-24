using NUnit.Framework;
using NUnit.Framework.Constraints;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What experience is worth: section 4 of the spec.</summary>
    public sealed class LevelWorthTests : ShopTestBase
    {
        private LevelWorth Worth => Story.Worth;

        [Test]
        public void ARecordSaysHowMuchThereIsAndForWhat()
        {
            Assert.That(Quests.SetWorth(Worth, "lower town"), Is.True);

            Assert.That(Worth.Name, Is.EqualTo("Lower Town"));
            Assert.That((Worth.Master, Worth.Levels, Worth.BattlesPart), Is.EqualTo((3.5f, 1.5f, .6f)));
            Assert.That(Worth.Experience, Near(5500f));
            Assert.That(Worth.MonsterShares, Near(16.5f));
            Assert.That(Worth.PerMonsterShare, Near(200f));
            Assert.That(Worth.QuestShares, Near(4f));
            Assert.That(Worth.PerQuestShare, Near(550f));
        }

        [Test]
        public void WithoutAPartForBattlesTheyGiveAll()
        {
            Records.Add(
                RecordKind.Level, "Harbour", "masterlevel", "2", "xp_levels", "1", "monster_1", "Cellar Rat;5",
                "quest_1", "Get Rich");

            Quests.SetWorth(Worth, "Harbour");
            Assert.That((Worth.Master, Worth.Levels, Worth.BattlesPart), Is.EqualTo((2f, 1f, 1f)));
            Assert.That(Worth.Experience, Near(2000f));
            Assert.That(Worth.PerMonsterShare, Near(400f));
            Assert.That(Worth.PerQuestShare, Is.EqualTo(0f));
        }

        [Test]
        public void ThereCanBeBlanksAroundAMonsterAndItsNumber()
        {
            Records.Add(
                RecordKind.Level, "Harbour", "masterlevel", "2", "xp_levels", "1", "monster_1", "Lamp Thief; 2",
                "monster_2", " Cellar Rat ; 5 ");

            Quests.SetWorth(Worth, "Harbour");
            Assert.That(Worth.MonsterShares, Near(8f));
        }

        [Test]
        public void WithoutAnySharesThereAreTen()
        {
            Records.Add(
                RecordKind.Level, "Harbour", "masterlevel", "2", "xp_levels", "1", "xp_battles", ".25", "quest_1",
                "Worth Nothing");

            Quests.SetWorth(Worth, "Harbour");
            Assert.That((Worth.MonsterShares, Worth.QuestShares), Is.EqualTo((10f, 10f)));
            Assert.That(Worth.PerMonsterShare, Near(50f));
            Assert.That(Worth.PerQuestShare, Near(150f));
        }

        [Test]
        public void NoLevelsGiveNoExperience()
        {
            Records.Add(RecordKind.Level, "Harbour", "masterlevel", "12", "xp_levels", "0", "xp_battles", ".5");

            Quests.SetWorth(Worth, "Harbour");
            Assert.That((Worth.Experience, Worth.PerMonsterShare, Worth.PerQuestShare), Is.EqualTo((0f, 0f, 0f)));
        }

        [Test]
        public void ANameThatNoRecordHasChangesNothing()
        {
            Quests.SetWorth(Worth, "Lower Town");

            Assert.That(Quests.SetWorth(Worth, "Nothing Known"), Is.False);
            Assert.That(Quests.SetWorth(Worth, null), Is.False);
            Assert.That((Worth.Name, Worth.Master), Is.EqualTo(("Lower Town", 3.5f)));
        }

        [Test]
        public void WhatASaveHadStays()
        {
            var unread = new byte[] { 1, 2, 3 };
            Worth.Unread = unread;

            Quests.SetWorth(Worth, "Lower Town");
            Assert.That(Worth.Unread, Is.SameAs(unread));
            Assert.That(unread, Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        private protected override void Fill()
        {
            Records.Add(RecordKind.Monster, "Cellar Rat");
            Records.Add(RecordKind.Monster, "Lamp Thief", "xp_shares", "1.5");
            Records.Add(RecordKind.Quest, "Mend The Lamp", "xp_shares", "3");
            Records.Add(RecordKind.Quest, "Get Rich", "xp_shares", "1");
            Records.Add(RecordKind.Quest, "Worth Nothing");
            Records.Add(
                RecordKind.Level, "Lower Town", "masterlevel", "3.5", "xp_levels", "1.5", "xp_battles", ".6",
                "monster_1", "Cellar Rat;12", "monster_2", "Lamp Thief;3", "quest_1", "Mend The Lamp", "quest_2",
                "Get Rich", "quest_3", "Worth Nothing");
        }

        private static IResolveConstraint Near(float number) => Is.EqualTo(number).Within(.1).Percent;
    }
}
