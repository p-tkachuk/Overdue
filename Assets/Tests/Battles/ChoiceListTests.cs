using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The lists of things and skills, and what is said of the row he points at.</summary>
    [TestFixture]
    public sealed class ChoiceListTests
    {
        private const string SKILLS = "BattleSkills 10,355 200x48|Jab|Mend|[Storm]";

        private ChoiceStage stage;

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        [Test]
        public void ThingsThatCanBeUsedInABattleAreListed()
        {
            stage.Data.Add("Tent", "type=item effect=add_hp:9 use_context=world use_target=party");
            stage.Data.Add("Ring", "type=aux effect=add_hp:9 use_target=party");
            stage.Things.Insert(1, new Thing("Tent"));
            stage.Things.Insert(1, new Thing("Ring"));
            stage.Things.Add(new Thing("Salt", 1234));
            stage.Data.Add("Salt", "type=item effect=hurt:1 use_target=monster");
            stage.Order(3);
            Assert.That(stage.Shown, Is.EqualTo("UseItemList 10,355 200x48|  2 Salve| 11 Bomb|1234 Salt"));
        }

        [Test]
        public void AThingOfUseToNobodyIsDim()
        {
            stage.Ground.Useless.UnionWith(new[] { "Salve Oda", "Salve Tam", "Bomb Gnaw", "Bomb Nib" });
            stage.Order(3);
            Assert.That(stage.Shown, Does.EndWith("|  2 Salve| 11 Bomb"));
            stage.Ground.Useless.Add("Salve Vex");
            stage.Press("TAB 3");
            Assert.That(stage.Shown, Does.EndWith("|[  2 Salve]| 11 Bomb"));
        }

        [Test]
        public void AListWithoutRowsIsUpToo()
        {
            stage.Data.Add("Ring", "type=aux effect=add_hp:9");
            stage.Things.Clear();
            stage.Things.Add(new Thing("Ring"));
            stage.Order(3);
            Assert.That(stage.Shown, Is.EqualTo("UseItemList 10,391 200x12"));
        }

        [Test]
        public void TheSkillClickedLastStandsOut()
        {
            stage.Order(5);
            Assert.That(stage.Shown, Is.EqualTo(SKILLS));
            stage.ClickRow(2, 3);
            Assert.That(stage.Heard, Is.EqualTo("select, select"));
            stage.Press("TAB 5");
            Assert.That(stage.Shown, Is.EqualTo(SKILLS.Replace("Mend", "Mend*")));
            stage.Press("1 TAB");
            stage.SetBouge(15f);
            stage.Press("5");
            Assert.That(stage.Shown, Is.EqualTo(SKILLS.Replace("Mend", "[Mend]*")));
        }

        [Test]
        public void SkillsAreDimByTheBarAndNotByWhatHeHas()
        {
            stage.Oda.Member.Bouge = 60f;
            stage.Press("5");
            Assert.That(stage.Shown, Is.EqualTo(SKILLS));
            stage.PointAtRow(3, 3);
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseBattleSkill, Oda, Storm"), "though it is dim");
        }

        [Test]
        public void EachOneHasHisOwnSkillThatStandsOut()
        {
            stage.Tam.Member.Skills.Add("Jab");
            stage.Tam.Member.Skills.Add("Mend");
            stage.Tam.Member.Bouge = 60f;
            stage.Begin();
            stage.Order(5);
            stage.ClickRow(2, 3);
            stage.PointAway();
            stage.Press("TAB TAB 5");
            Assert.That(stage.Shown, Is.EqualTo("BattleSkills 430,367 200x36|Jab|Mend"));
        }

        [TestCase(3, 1, 2, "ClickToUseItem, Oda, Salve", "0 0 0", "SelectItemToUse, Oda")]
        [TestCase(5, 1, 3, "ClickToUseBattleSkill, Oda, Jab", "10 0 0", "SelectBattleSkill, Oda")]
        [TestCase(5, 3, 3, "NotEnoughBougeToUseSkill, Oda", "0 0 0", "SelectBattleSkill, Oda")]
        [TestCase(4, 1, 2, "ClickToChooseMystechFunction, Oda", "0 0 0", "SelectMystechFunction, Oda")]
        [TestCase(4, 2, 2, "ClickToChooseMystechFunction, Oda", "0 0 0", "SelectMystechFunction, Oda")]
        public void HeIsToldAboutTheRow(int command, int row, int rows, string help, string cost, string after)
        {
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellRows.Add(new SpellRow(1, "Mist", false));
            stage.Order(command);
            CheckRow(row, rows, help, cost, after);
        }

        [TestCase(1, "InsufficientHarmonyForMystechDevice, Oda, the Charm", "0 0 0")]
        [TestCase(2, "InsufficientCurrentNrgForMystechDevice, Oda, the Charm", "0 0 0")]
        [TestCase(3, "ClickToUseMystechDevice, Oda, the Charm", "0 5 20")]
        public void HeIsToldAboutThePower(int row, string help, string cost)
        {
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellPowers[0] = new[]
            {
                ChoiceData.Power(4, 20, SpellLack.Harmony), ChoiceData.Power(2, 10, SpellLack.Nrg),
                ChoiceData.Power(1, 5),
            };
            stage.Order(4);
            CheckRow(row, 3, help, cost, "SelectMystechLevel, Oda");
        }

        [Test]
        public void BelowTheLastRowHeIsToldToSelectInEveryFrame()
        {
            stage.Order(3);
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.PointAtRow(3, 2);
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectItemToUse, Oda"));
        }

        [Test]
        public void BelowTheLastRowTheListForgetsWhereHeWas()
        {
            stage.Order(3);
            stage.PointAtRow(1, 2);
            stage.PointAtRow(3, 2);
            stage.PointAtRow(1, 2);
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseItem, Oda, Salve"));
        }

        [Test]
        public void WhileThePointerStaysAtARowNothingMoreIsSaidOfIt()
        {
            stage.Order(3);
            stage.PointAtRow(1, 2);
            stage.Things.RemoveAt(0);
            stage.Frame();
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseItem, Oda, Salve"));
            stage.PointAtRow(2, 2);
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectItemToUse, Oda"), "there is only the Bomb now");
        }

        [Test]
        public void AListThatIsMadeAnewSaysTheSameRowAgain()
        {
            stage.Order(3);
            stage.PointAtRow(1, 2);
            stage.Press("TAB 2 1 TAB 3");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseItem, Oda, Salve"));
        }

        [Test]
        public void AListKnowsWhereThePointerWasWhenItComesUpAgain()
        {
            stage.Order(5);
            stage.PointAtRow(1, 3);
            stage.Press("TAB 2 1 TAB 5");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToMove, Oda"), "nothing is said of the same row");
            Assert.That(stage.Cost, Is.EqualTo("10 0 0"));
            stage.Press("TAB");
            stage.PointAway();
            stage.Press("5");
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectBattleSkill, Oda"));
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"));
        }

        [Test]
        public void ACostStaysUntilARowIsTaken()
        {
            stage.Tam.Member.Skills.Add("Jab");
            stage.Tam.Member.Bouge = 60f;
            stage.Begin();
            stage.Order(5);
            stage.PointAtRow(1, 3);
            stage.Press("TAB");
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"));
            stage.Press("3");
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"), "only the list of skills has it");
            stage.Press("TAB TAB 5");
            Assert.That(stage.Shown, Does.StartWith("BattleSkills 430"));
            Assert.That(stage.Cost, Is.EqualTo("10 0 0"));
            stage.Press("1 TAB 5");
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"));
        }

        [Test]
        public void TheNextListSaysNothingAtFirst()
        {
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellRows.Add(new SpellRow(1, "Mist", true));
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(4, 20), ChoiceData.Power(2, 10) };
            stage.Order(4);
            stage.Hold(185, 370);
            Assert.That(stage.Shown, Does.StartWith("MystechLevelList"));
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToChooseMystechFunction, Oda"));
            stage.Release();
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseMystechDevice, Oda, the Charm"));
        }

        private void CheckRow(int row, int rows, string help, string cost, string after)
        {
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.PointAtRow(row, rows);
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
            Assert.That(stage.Cost, Is.EqualTo(cost));
            stage.PointAway();
            Assert.That(stage.Choice.Help, Is.EqualTo(after));
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"));
        }
    }
}
