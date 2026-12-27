using NUnit.Framework;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>All that can be chosen with keys alone. The pointer lies on nothing.</summary>
    [TestFixture]
    public sealed class ChoiceKeyTests
    {
        private ChoiceStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ChoiceStage();
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellRows.Add(new SpellRow(1, "Mist", true));
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(2, 10), ChoiceData.Power(1, 5) };
        }

        [TestCase("1", true)]
        [TestCase("0", true)]
        [TestCase("7", true)]
        [TestCase("ENTER", true)]
        [TestCase("KP_ENTER", true)]
        [TestCase("SPACE", true)]
        [TestCase("TAB", true)]
        [TestCase("MOUSE1", true)]
        [TestCase("MOUSE2", true)]
        [TestCase("ESCAPE", true)]
        [TestCase("a", false)]
        [TestCase("F1", false)]
        [TestCase("UPARROW", false)]
        public void SomeKeysAreForTheBattle(string key, bool isTaken)
        {
            Assert.That(stage.Choice.Press(key), Is.EqualTo(isTaken));
        }

        [TestCase("TAB", "Tam")]
        [TestCase("MOUSE2", "Tam")]
        [TestCase("TAB TAB", "Oda")]
        [TestCase("ESCAPE", "Tam")]
        public void TabGoesToTheNextWhoCanChoose(string keys, string asked)
        {
            stage.Press(keys);
            Assert.That(stage.Choice.Asked.Member.Name, Is.EqualTo(asked));
            Assert.That(stage.Asked + stage.News, Is.Empty);
        }

        [Test]
        public void TabStaysWhenNobodyElseCanChoose()
        {
            stage.Tam.Gauge = 0f;
            stage.Press("TAB");
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Oda));
        }

        [TestCase("1", "TAB")]
        [TestCase("2", "MOUSE2")]
        [TestCase("3", "ESCAPE")]
        [TestCase("3 1", "TAB")]
        [TestCase("4 1", "ESCAPE")]
        [TestCase("4 1 1", "MOUSE2")]
        public void GoingBackLeadsToTheCommands(string keys, string back)
        {
            stage.Press(keys);
            Assert.That(stage.Choice.Press(back), Is.True);
            stage.Frame();
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_norm 12,363"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.Viewed, Does.EndWith("let go"));
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
            Assert.That(stage.Aim, Does.StartWith("Nowhere"));
        }

        // The numbers of commands and rows, and what is heard.
        [TestCase("6", "error")]
        [TestCase("7", "")]
        [TestCase("0", "")]
        [TestCase("2", "select")]
        [TestCase("3 3", "select, select")]
        [TestCase("3 0", "select, select")]
        [TestCase("5 3", "select, select")]
        [TestCase("4 2", "select")]
        [TestCase("4 1 2", "select")]
        [TestCase("1 7", "select")]
        [TestCase("2 3", "select")]
        public void NumbersChooseWhatIsThereAndWhatIsNot(string keys, string heard)
        {
            stage.Press(keys);
            Assert.That(stage.Heard, Is.EqualTo(heard));
        }

        // What is aimed at, and what is said of it; empty where nothing is.
        [TestCase("1", "Open Gnaw", "")]
        [TestCase("1 2", "Open Nib", "AttackWith, Oda, Nib, Stick")]
        [TestCase("1 2 3", "Open Nib", "AttackWith, Oda, Nib, Stick")]
        [TestCase("3 1", "Open kindly Oda", "ClickToUseOn, Oda, Salve, Oda")]
        [TestCase("3 1 2", "Open kindly Vex", "ClickToUseOn, Oda, Salve, Vex")]
        [TestCase("3 2", "Open Gnaw", "ClickToUseOn, Oda, Bomb, Gnaw")]
        [TestCase("3 1 TAB 3 2", "Open Gnaw", "ClickToUseOn, Oda, Bomb, Gnaw")]
        [TestCase("3 1 TAB 3 2 2", "Open Nib", "ClickToUseOn, Oda, Bomb, Nib")]
        [TestCase("4 1", "Open Gnaw", "UseMystechDeviceOnEnemy, Oda, the Charm, Gnaw")]
        [TestCase("2 TAB 4 1", "Open kindly Oda", "UseMystechDeviceOnFriend, Oda, the Charm, Oda")]
        [TestCase("2 TAB 1 TAB 4 1", "Open Gnaw", "UseMystechDeviceOnEnemy, Oda, the Charm, Gnaw")]
        [TestCase("5 1", "Open Gnaw", "ClickToDoOnNumbered, Oda, Jab, Gnaw, 4")]
        [TestCase("5 2", "Open kindly Oda", "ClickToDoOn, Oda, Mend, Oda")]
        [TestCase("5 2 2", "Open kindly Oda Vex Tam", "ClickToDoOn, Oda, Mend, Vex")]
        [TestCase("5 2 9", "Nowhere kindly", "ClickToDoOn, Oda, Mend, Oda")]
        [TestCase("5 3 1", "Nowhere", "")]
        [TestCase("3 7", "Nowhere", "")]
        public void ANumberAimsAtOnce(string keys, string aim, string help)
        {
            stage.Press(keys);
            Assert.That(stage.Aim, Is.EqualTo(aim));
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
        }

        [Test]
        public void AStrikeAimsAtTheFirstWhoCanBeReached()
        {
            stage.Ground.Far.Add("1-4");
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open Nib"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 5"));
            stage.Ground.Far.Add("1-5");
            stage.Press("TAB 1");
            Assert.That(stage.Aim, Is.EqualTo("TooFar Gnaw"));
            stage.Gnaw.Member.Health = 0f;
            stage.Press("TAB 1");
            Assert.That(stage.Aim, Is.EqualTo("TooFar Nib"));
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"), "he is dying");
        }

        [Test]
        public void AThingOrASkillAimsAtTheDeadTooAndAsksForNoWay()
        {
            stage.Ground.Blocked.UnionWith(new[] { "1-4", "1-5" });
            stage.Gnaw.Member.Health = 0f;
            stage.Press("5 1");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToDoOnNumbered, Oda, Jab, Gnaw, 4"));
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"), "an aim at a dead enemy is gone in the same frame");
            stage.Ground.Useless.Add("Jab Gnaw");
            stage.Press("TAB 5 1");
            Assert.That(stage.Aim, Is.EqualTo("Open Nib"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, let go, from 1"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Does.EndWith("Skill Oda Nib Jab"));
        }

        [Test]
        public void MystechAimsAtTheDyingTooAndTheMarkIsGoneAtOnce()
        {
            stage.Gnaw.Member.Health = 0f;
            stage.Press("4 1");
            Assert.That(stage.Choice.Help, Is.EqualTo("UseMystechDeviceOnEnemy, Oda, the Charm, Gnaw"));
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
        }

        [Test]
        public void TheFirstAimOfASkillIsKindForThePartyAlone()
        {
            stage.Data.Add("Cheer", "effect=haste:1 use_target=monster bouge_cost=5");
            stage.Oda.Member.Skills.Add("Cheer");
            stage.Begin();
            stage.Press("5 4");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open kindly Gnaw"), "but then it goes by what it does");
        }

        [Test]
        public void AThingForNobodyLeavesTheKeysToTheParty()
        {
            stage.Ground.Useless.UnionWith(new[] { "Bomb Gnaw", "Bomb Nib" });
            stage.Press("3 2");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.EqualTo("CantUseOnAnyone, Oda, Bomb"));
            stage.Press("2");
            Assert.That(stage.Aim, Is.EqualTo("Refused Vex"));
        }

        [Test]
        public void ASkillForNobodyLeavesTheKeysAsTheyWere()
        {
            stage.Ground.Useless.UnionWith(new[] { "Jab Gnaw", "Jab Nib" });
            stage.Press("5 1 2");
            Assert.That(stage.Aim, Is.EqualTo("Refused Nib"));
        }

        [Test]
        public void ClicksDoNotAim()
        {
            stage.Order(1);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            stage.Press("TAB");
            stage.Order(2);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            stage.Press("TAB");
            stage.Order(3);
            stage.ClickRow(1, 2);
            stage.PointAway();
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.IsAiming, Is.True);
        }

        [Test]
        public void ThePlacesOfTheDeadDoNotCloseUp()
        {
            stage.Enemy("Rax", 10);
            stage.Frame();
            stage.Battle.Fighters.Remove(stage.Gnaw);
            stage.Frame();
            stage.Press("1 1");
            Assert.That(stage.Aim, Is.EqualTo("Open Nib"));
            stage.Press("3");
            Assert.That(stage.Aim, Is.EqualTo("Open Rax"));
        }
    }
}
