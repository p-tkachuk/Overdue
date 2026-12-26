using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Quests and shops: sections 4 and 5.</summary>
    public sealed class RecordShopTests
    {
        [TestCase("add_quest \"Find It\"", "give quest Find It")]
        [TestCase("complete_quest which$", "complete Find It")]
        [TestCase("cancel_quest \"Find It\"", "cancel Find It")]
        [TestCase("applylevelconfiguration yard", "worth of yard")]
        public void AsksTheRulesOfQuests(string line, string asked)
        {
            var stage = new RecordStage();
            stage.SetText("which$", "Find It");
            stage.Say(line);
            Assert.That(stage.TakeSaid(), Is.EqualTo(asked));
        }

        [TestCase("done", 2)]
        [TestCase("begun", 1)]
        [TestCase("other", 0)]
        public void TellsHowAQuestStands(string name, int answer)
        {
            var stage = new RecordStage();
            stage.Story.Quests.All.Add(new Quest("Begun"));
            stage.Story.Quests.All.Add(new Quest("Done") { IsDone = true });
            Assert.That(stage.Ask($"is_quest_done {name} v"), Is.EqualTo(answer));
        }

        [Test]
        public void TellsOnceThatThereIsAQuest()
        {
            var stage = new RecordStage();
            stage.Story.Quests.All.Add(new Quest("old"));
            Assert.That(stage.Orders.TakeNews(), Is.False);
            stage.Say("complete_quest old");
            Assert.That(stage.Orders.TakeNews(), Is.False);
            stage.Say("add_quest old");
            Assert.That(stage.Orders.TakeNews(), Is.True, "given before, too");
            stage.Say("add_quest new").Say("add_quest other");
            Assert.That(stage.Orders.TakeNews(), Is.True);
            Assert.That(stage.Orders.TakeNews(), Is.False);
            stage.Say("add_quest new");
            stage.Orders.Begin(new Story());
            Assert.That(stage.Orders.TakeNews(), Is.False, "of the story before");
        }

        [Test]
        public void FillsTheActiveShop()
        {
            var stage = new RecordStage();
            stage.Say("shop_create Store").Say("shop_create Stall").Say("shop_set_active Stall");
            stage.Say("shop_add_object lamp 5").Say("shop_add_object rope 2.5").Say("shop_add_object hat");
            stage.Say("shop_picture front.png").Say("shop_slogan \"Come in\"");
            Assert.That(stage.Story.Shops.All.Select(shop => (shop.Name, shop.Picture, shop.Slogan)),
                Is.EqualTo(new[] { ("Store", null, null), ("Stall", "front.png", "Come in") }));
            Assert.That(stage.TakeSaid(), Is.EqualTo("stock 5 lamp; stock 3 rope"));
        }

        [Test]
        public void DoesNothingWithoutAnActiveShop()
        {
            var stage = new RecordStage();
            stage.Say("shop_create Store").Say("shop_picture front.png").Say("shop_slogan Hello");
            stage.Say("shop_start 4:50");
            Assert.That(stage.Orders.Shop, Is.Null);
            stage.Orders.LeaveShop();
            Assert.That(stage.TakeSaid(), Is.Empty);
        }

        [TestCase("shop_start 4:50", "entry 4:50")]
        [TestCase("shop_start 4:50 more", "entry 4:50")]
        public void OpensAShopAndRunsTheEntryBehindIt(string line, string entry)
        {
            var stage = Opened(line);
            Assert.That(stage.Orders.Shop.Shop.Name, Is.EqualTo("Store"));
            Assert.That(stage.TakeSaid(), Is.Empty);
            bool wasOpen = true;
            stage.Requests.WhenRun = () => wasOpen = stage.Orders.Shop != null || stage.Story.Shops.All.Count > 0;
            stage.Orders.LeaveShop();
            Assert.That(stage.TakeSaid(), Is.EqualTo("leave Store; " + entry));
            Assert.That(wasOpen, Is.False, "the shop is gone before the entry");
            stage.Orders.LeaveShop();
            Assert.That(stage.TakeSaid(), Is.Empty);
        }

        [Test]
        public void LeavesAShopWithNothingToTradeAtOnce()
        {
            var stage = new RecordStage();
            stage.Shops.HasTrade = false;
            stage.Say("shop_create Store").Say("shop_set_active Store").Say("shop_start 4:50");
            Assert.That(stage.Orders.Shop, Is.Null);
            Assert.That(stage.TakeSaid(), Is.EqualTo("leave Store; entry 4:50"));
        }

        [Test]
        public void KeepsAShopOpenThatTheEntryOpens()
        {
            RecordStage stage = Opened("shop_start 4:50");
            stage.Requests.WhenRun = () =>
            {
                stage.Requests.WhenRun = null;
                stage.Say("shop_create Next").Say("shop_set_active Next").Say("shop_start 4:60");
            };
            stage.Orders.LeaveShop();
            Assert.That(stage.Orders.Shop.Shop.Name, Is.EqualTo("Next"));
            stage.Orders.LeaveShop();
            Assert.That(stage.TakeSaid(), Is.EqualTo("leave Store; entry 4:50; leave Next; entry 4:60"));
        }

        [Test]
        public void ForgetsTheShopWithTheStory()
        {
            RecordStage stage = Opened("shop_start 4:50");
            stage.Orders.Begin(new Story());
            Assert.That(stage.Orders.Shop, Is.Null);
            stage.Orders.LeaveShop();
            Assert.That(stage.TakeSaid(), Is.Empty);
        }

        private static RecordStage Opened(string line) =>
            new RecordStage().Say("shop_create Store").Say("shop_set_active Store").Say(line);
    }
}
