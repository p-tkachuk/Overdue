using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>The best gear, none at all, and the shields.</summary>
    public class KitButtonTests
    {
        [Test]
        public void TheBestGearGoesByTheWorthOfTheDevices()
        {
            KitStage stage = new KitStage().Carry("Lamp, Core, Pie").Begin("Rho", true);
            stage.Best.Clicked();
            Assert.That(stage.Done, Is.EqualTo("sort, best Rho: Core 3, Lamp none"));
            Assert.That(
                (stage.Desk.Notice, stage.Machine.Heard()), Is.EqualTo(("BestItemsEquipped 2", "select_yes")));
        }

        [Test]
        public void TheWorthOfADeviceIsThatForTheMember()
        {
            KitStage stage = new KitStage().Carry("Core");
            stage.Rules.Record("Core", "type=mystech worth=5 for=Paco");
            stage.Begin("Paco", true);
            stage.Best.Clicked();
            Assert.That(stage.Rules.Done.Last(), Is.EqualTo("best Paco: Core 5"));
        }

        [Test]
        public void EverythingButTheWeaponComesOff()
        {
            KitStage stage = new KitStage().Wear("Rho", "Hat Stick Cell Core Ring").Begin("Rho", true);
            stage.AllOff.Clicked();
            Assert.That(stage.Rules.Done.OrderBy(one => one), Is.EqualTo(
                new[] { "off Rho Cell", "off Rho Core", "off Rho Hat", "off Rho Ring" }));
            Assert.That(
                (stage.Desk.Notice, stage.Machine.Heard()), Is.EqualTo(("AllItemsUnequipped 2", "select_yes")));
            Assert.That(stage.Slot(3).Help, Is.EqualTo("SelectToEquip(SlotName3)"));
        }

        [Test]
        public void TheSlotsShowTheBestGear()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Of("Rho").Worn.Add(new Overdue.Stories.Thing("Hat"));
            stage.Best.Clicked();
            Assert.That(stage.Slot(3).Help, Is.EqualTo("SlotWithDescription(SlotName3, Tall)"));
        }

        [Test]
        public void ShieldsAreSetWithOneSoundAtATime()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            foreach (int number in new[] { 40, 55 })
            {
                stage.Painter.Shields.Bar.Value = number;
                stage.Painter.Shields.Changed();
            }

            Assert.That(stage.Done, Is.EqualTo("shields Rho 40, shields Rho 55"));
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));
            stage.Painter.Shields.Settled();
            Assert.That(stage.Machine.Heard(), Is.Empty);
            stage.Painter.Shields.Changed();
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));
        }

        [Test]
        public void AClickThatSetsTheShieldsIsHeardOnce()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Click(370, 220);
            stage.Painter.Shields.Changed();
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));
            stage.Painter.Shields.Settled();
            Assert.That(stage.Machine.Heard(), Is.Empty);
        }

        [Test]
        public void TheShieldsAreHeardAgainAfterAnotherPage()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Painter.Shields.Changed();
            stage.Page.Hide();
            stage.Page.Show(0);
            stage.Machine.Heard();
            stage.Painter.Shields.Changed();
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));
        }

        [TestCase(370, 220, "okay")]
        [TestCase(150, 300, "")]
        public void OnlyAClickOnTheShieldsIsHeardWhenNothingChanges(int x, int y, string sound)
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Click(x, y);
            stage.Machine.Heard();
            stage.Painter.Shields.Settled();
            Assert.That(stage.Machine.Heard(), Is.EqualTo(sound));
            stage.Painter.Shields.Settled();
            Assert.That(stage.Machine.Heard(), Is.Empty);
        }

        [Test]
        public void OnlyTheLastClickCountsForTheShields()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Click(370, 220);
            stage.Click(20, 400);
            stage.Machine.Heard();
            stage.Painter.Shields.Settled();
            Assert.That(stage.Machine.Heard(), Is.Empty);
        }
    }
}
