using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Things and money: section 3, and how words are read, section 1.</summary>
    public sealed class RecordThingTests
    {
        [TestCase("addnew_to_inventory \"Oil Lamp\"", "give 1 Oil Lamp")]
        [TestCase("addnew_to_inventory rope 3", "give 3 rope")]
        [TestCase("addnew_to_inventory which$ many", "give 5 string")]
        [TestCase("AddNew_To_Inventory rope 2.5", "give 3 rope")]
        [TestCase("addnew_to_inventory rope -2.5", "give -2 rope")]
        [TestCase("addnew_to_inventory", "")]
        [TestCase("remove_from_inventory rope", "take 1 rope")]
        [TestCase("remove_from_inventory rope many", "take 5 rope")]
        [TestCase("equip_item rope", "Bo puts on rope, of 2")]
        [TestCase("equip_item hat", "")]
        public void AsksTheRulesOfThings(string line, string asked)
        {
            var stage = new RecordStage();
            stage.Carry("Rope", 2);
            stage.Carry("Rope", 4);
            stage.SetText("which$", "string");
            stage.SetNumber("many", 4.6);
            stage.Say(line);
            Assert.That(stage.TakeSaid(), Is.EqualTo(asked).IgnoreCase);
        }

        [TestCase("addnew_to_inventory nothing", true)]
        [TestCase("addnew_to_inventory rope", false)]
        [TestCase("remove_from_inventory hat", true)]
        [TestCase("remove_from_inventory rope 5", false)]
        [TestCase("equip_item hat", true)]
        [TestCase("equip_item rope", false)]
        [TestCase("applylevelconfiguration nothing", true)]
        [TestCase("applylevelconfiguration yard", false)]
        [TestCase("add_battle_skill nothing", true)]
        [TestCase("add_battle_skill hop", false)]
        [TestCase("shop_set_active nothing", true)]
        [TestCase("shop_add_object lamp 1", true)]
        [TestCase("setplayercurrenthp Eve 5", true)]
        [TestCase("setplayercurrenthp Ada 5", false)]
        [TestCase("check_stat Eve block v", true)]
        public void LogsAMistakeOnceInAStory(string line, bool isLogged)
        {
            var stage = new RecordStage();
            stage.Carry("rope", 2);
            stage.Say(line).Say(line);
            Assert.That(stage.Logged, Has.Count.EqualTo(isLogged ? 1 : 0));
            if (isLogged)
            {
                Assert.That(stage.Logged[0], Does.Contain(line.Split(' ')[0]).And.Contain(line.Split(' ')[1]));
            }

            stage.Orders.Begin(new Story());
            stage.Logged.Clear();
            stage.Say("addnew_to_inventory nothing");
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [Test]
        public void TellsHowManyTheFirstEntryHas()
        {
            var stage = new RecordStage();
            stage.Carry("Cell", 2);
            stage.Carry("Rope");
            stage.Carry("Cell", 5);
            Assert.That(stage.Ask("is_in_inventory cell v"), Is.EqualTo(2));
            Assert.That(stage.Ask("is_in_inventory hat v"), Is.EqualTo(0));
        }

        [Test]
        public void TellsWhatMembersWear()
        {
            var stage = new RecordStage();
            stage.Carry("hat");
            stage.Cy.Worn.Add(new Thing("Belt"));
            stage.Cy.Worn.Add(new Thing("Ring"));
            stage.Dee.Worn.Add(new Thing("Coat"));
            Assert.That(stage.Ask("is_equipped ring v"), Is.EqualTo(1));
            Assert.That(stage.Ask("is_equipped coat v"), Is.EqualTo(0), "worn by one who is not in the party");
            Assert.That(stage.Ask("is_equipped hat v"), Is.EqualTo(0), "carried");
        }

        [Test]
        public void TellsWhatThePartyHasWhoeverWearsIt()
        {
            var stage = new RecordStage();
            stage.Carry("Hat");
            stage.Cy.Worn.Add(new Thing("Ring"));
            stage.Dee.Worn.Add(new Thing("Coat"));
            Assert.That(stage.Ask("is_owned hat v"), Is.EqualTo(1));
            Assert.That(stage.Ask("is_owned ring v"), Is.EqualTo(1));
            Assert.That(stage.Ask("is_owned coat v"), Is.EqualTo(1), "worn by one who is not in the party");
            Assert.That(stage.Ask("is_owned rope v"), Is.EqualTo(0));
        }

        [TestCase("set_money 30", 30)]
        [TestCase("set_money 30.5", 31)]
        [TestCase("add_money 30", 130)]
        [TestCase("add_money price", 102)]
        [TestCase("add_money debt", 70)]
        [TestCase("add_money 2147483647", Party.MOST_MONEY)]
        [TestCase("remove_money 30", 70)]
        [TestCase("remove_money price", 97)]
        [TestCase("remove_money 300", 0)]
        [TestCase("check_money v", 100)]
        public void CountsMoney(string line, int left)
        {
            var stage = new RecordStage();
            stage.SetNumber("price", 2.3);
            stage.SetNumber("debt", -30);
            stage.Party.Money = 100;
            double? answer = stage.Ask(line);
            Assert.That(stage.Party.Money, Is.EqualTo(left));
            Assert.That(answer, Is.EqualTo(line.EndsWith("v") ? 100 : (double?)null));
        }

        [Test]
        public void DoesNothingBeforeAStory()
        {
            var stage = new RecordStage(hasBegun: false);
            stage.Say("addnew_to_inventory rope").Say("add_quest Find").Say("shop_create Store").Say("setpartylevel 5");
            stage.Tell("resetbattle *");
            Assert.That(stage.Ask("check_money v"), Is.Null);
            Assert.That(stage.TakeSaid(), Is.Empty);
        }

        [Test]
        public void GoesToTheStoryThatBeganLast()
        {
            var stage = new RecordStage();
            stage.Party.Money = 5;
            var next = new Story();
            stage.Orders.Begin(next);
            stage.Say("add_money 7");
            Assert.That((stage.Party.Money, next.Party.Money), Is.EqualTo((5, 7)));
        }
    }
}
