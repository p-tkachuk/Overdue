using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The five slots of a member, and the list of what could go into one of them.</summary>
    public class KitSlotTests
    {
        [Test]
        public void ThingsGoIntoTheFirstFreeSlotOfTheirKind()
        {
            KitStage stage = new KitStage().Wear("Rho", "Hat Cell Ring Stick").Begin("Rho", true);
            Assert.That(Slots(stage), Is.EqualTo("Stick -- Cell Hat Ring"));
        }

        [TestCase(0, "Club, Pie", "", "Club")]
        [TestCase(0, "Club, Stick", "Stick", "KeepGear(Stick) Club Stick")]
        [TestCase(2, "Cell, Cell, Hat", "", "NoGear Cell Cell")]
        [TestCase(3, "Ring, Belt", "Hat", "NoGear KeepGear(Hat) Belt Ring")]
        [TestCase(4, "Ring, Belt", "Hat", "NoGear Belt Ring")]
        [TestCase(3, "Pie", "Hat", "NoGear KeepGear(Hat)")]
        public void TheListHasWhatCanGoThere(int slot, string carried, string worn, string rows)
        {
            KitStage stage = new KitStage().Carry(carried);
            if (worn.Length > 0)
            {
                stage.Wear("Paco", worn);
            }

            stage.Begin("Paco", true);
            stage.Slot(slot).Clicked();
            Assert.That(
                (KitStage.RowsOf(stage.Choice), stage.Done), Is.EqualTo((rows, "sort")));
        }

        [Test]
        public void OnlyWhatHeCanWearIsListed()
        {
            KitStage stage = new KitStage().Carry("Club, Stick").Begin("Rho", true);
            stage.Slot(0).Clicked();
            Assert.That(KitStage.RowsOf(stage.Choice), Is.EqualTo("Stick"));
        }

        [Test]
        public void DevicesThatWereMadeComeFirstWhenTheyCanBeUsed()
        {
            KitStage stage = new KitStage().Carry("Core, Core, Husk, Arc, Lamp, lantern, Lamp").Wear("Rho", "Lamp");
            stage.Rules.Record("Arc", "type=mystech fixed=1");
            stage.Rules.Record("lantern", "type=mystech fixed=1 shown=LAMP");
            stage.Begin("Rho", true);
            stage.Slot(1).Clicked();
            Assert.That(KitStage.RowsOf(stage.Choice), Is.EqualTo("NoGear KeepGear(Lamp) Core Core Arc Lamp"));
        }

        [Test]
        public void AFixedDeviceStandsBesideTheOneThatIsKept()
        {
            KitStage stage = new KitStage().Carry("Lamp").Wear("Rho", "Lamp").Begin("Rho", true);
            stage.Slot(1).Clicked();
            Assert.That(KitStage.RowsOf(stage.Choice), Is.EqualTo("NoGear KeepGear(Lamp) Lamp"));
        }

        [TestCase(0, "Hat", "Stick")]
        [TestCase(3, "Pie", "Stick")]
        [TestCase(1, "Husk", "Stick")]
        public void WithNothingToChooseThereIsANotice(int slot, string carried, string worn)
        {
            KitStage stage = new KitStage().Carry(carried).Wear("Rho", worn).Begin("Rho", true);
            stage.Slot(slot).Clicked();
            Assert.That(
                (stage.Choice, stage.Slot(slot) != null, stage.Desk.Notice, stage.Machine.Heard()),
                Is.EqualTo(((PickList)null, true, "NoAvailableSubstitutionsInPartyInventory 2", "")));
        }

        [Test]
        public void TheListOpensWithTheKeysAndSilently()
        {
            KitStage stage = new KitStage().Carry("Ring").Wear("Rho", "Hat").Begin("Rho", true);
            stage.Click(335, 370);
            Assert.That(
                (stage.Choice.Chosen, stage.Choice.Help, stage.Painter.Shown, stage.Machine.Heard()),
                Is.EqualTo((0, "SelectGear", "Rho", "")));
            Assert.That((stage.Board.WithKeys == stage.Choice, stage.PointerAt.X), Is.EqualTo((true, 335f)));
        }

        [Test]
        public void EachListForASlotBeginsAtItsTop()
        {
            KitStage stage = new KitStage().Carry("Ring").Wear("Rho", "Hat").Begin("Rho", true);
            stage.Slot(3).Clicked();
            stage.ComeTo(stage.Choice, 2);
            stage.Choice.Top = 1;
            stage.Press("ESCAPE");
            stage.Slot(3).Clicked();
            Assert.That(
                (stage.Choice.Chosen, stage.Choice.Top, stage.Choice.Help), Is.EqualTo((0, 0, "SelectGear")));
        }

        [TestCase(3, "Hat", 0, "Rho, Rho-Hat at Aux", "UnequipSlot(Hat)")]
        [TestCase(3, "Hat", 1, "Rho", "KeepEquipped(Hat)")]
        [TestCase(3, "Hat", 2, "Rho, Rho-Hat+Belt at Aux", "EquipPlain(Belt)")]
        [TestCase(4, "Hat", 0, "Rho", "UnequipSlot(--)")]
        [TestCase(4, "Hat", 2, "Rho, Rho+Ring at Aux", "EquipWithDescription(Ring, Small)")]
        [TestCase(2, "Cell", 2, "Rho, Rho-Cell+Cell at Shield", "EquipWithDescription(Cell, Full)")]
        public void ARowThatIsComeToIsCompared(int slot, string worn, int row, string shown, string help)
        {
            KitStage stage = new KitStage().Carry("Ring, Belt, Cell").Wear("Rho", worn).Begin("Rho", true);
            stage.Slot(slot).Clicked();
            stage.ComeTo(stage.Choice, stage.Choice.Rows.Count - 1);
            stage.Desk.Say("Old", 5f);
            stage.Machine.Heard();
            stage.ComeTo(stage.Choice, row);
            Assert.That((stage.Painter.Shown, stage.Choice.Help), Is.EqualTo((shown, help)));
            Assert.That((stage.Desk.Notice, stage.Machine.Heard()), Is.EqualTo(((string)null, "movesel3")));
        }

        [TestCase(0, "Stick", 1, "on Rho Stick", "Equipped(SlotName0, Stick)")]
        [TestCase(1, "", 1, "on Rho Core", "NeedsShieldCell")]
        [TestCase(1, "Cell", 1, "on Rho Core", "Equipped(SlotName1, Core)")]
        [TestCase(1, "Cell Core", 0, "off Rho Core", "Unequipped(SlotName1, Core)")]
        [TestCase(2, "Cell", 0, "off Rho Cell", "Unequipped(SlotName2, Cell)")]
        [TestCase(2, "Core Cell", 0, "off Rho Cell", "DeviceNeedsShieldCell")]
        [TestCase(2, "Core Cell", 2, "on Rho Cell", "Equipped(SlotName2, Cell)")]
        [TestCase(3, "Hat", 2, "off Rho Hat, on Rho Belt", "Equipped(SlotName3, Belt)")]
        [TestCase(4, "Hat Ring", 2, "off Rho Ring, on Rho Belt", "Equipped(SlotName4, Belt)")]
        [TestCase(4, "Hat", 1, "on Rho Belt", "Equipped(SlotName4, Belt)")]
        [TestCase(4, "Hat", 0, "", null)]
        [TestCase(3, "Hat", 1, "", null)]
        public void AStartedRowIsDone(int slot, string worn, int row, string done, string notice)
        {
            KitStage stage = new KitStage().Carry("Stick, Belt, Cell, Core");
            stage.Wear("Rho", slot == 0 ? "Stick" : worn.Length == 0 ? "Stick" : worn).Begin("Rho", true);
            stage.Slot(slot).Clicked();
            stage.Rules.Done.Clear();
            stage.Desk.Say("Old", 5f);
            stage.Start(stage.Choice, row);
            Assert.That(stage.Done, Is.EqualTo(done));
            Assert.That(
                (stage.Desk.Notice, stage.Machine.Heard()),
                Is.EqualTo((notice == null ? null : notice + " 2", "chng_good")));
        }

        [Test]
        public void TheListClosesWhenARowIsStarted()
        {
            KitStage stage = new KitStage().Carry("Ring").Wear("Rho", "Hat Belt").Begin("Rho", true);
            stage.Slot(3).Clicked();
            stage.ComeTo(stage.Choice, 2);
            stage.Start(stage.Choice, 2);
            Assert.That(
                (stage.Choice, stage.Painter.Shown, stage.Board.WithKeys == stage.Slot(3), stage.PointerAt.Y),
                Is.EqualTo(((PickList)null, "Rho", true, 370f)));
            Assert.That(Slots(stage), Is.EqualTo("-- -- -- Belt Ring"));
        }

        [Test]
        public void EscapeGivesUp()
        {
            KitStage stage = new KitStage().Carry("Ring").Wear("Rho", "Hat").Begin("Rho", true);
            stage.Slot(4).Clicked();
            stage.ComeTo(stage.Choice, 1);
            stage.Machine.Heard();
            Assert.That(stage.Page.Press("ESCAPE", HeldKeys.None), Is.True);
            Assert.That(
                (stage.Choice, stage.Painter.Shown, stage.Machine.Heard(), stage.Rules.Done.Count),
                Is.EqualTo(((PickList)null, "Rho", "error", 1)));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slot(4)));
            Assert.That(stage.Page.Press("ESCAPE", HeldKeys.None), Is.False);
        }

        [Test]
        public void EscapeIsForTheMenuWhenSomethingElseHasTheKeys()
        {
            KitStage stage = new KitStage().Carry("Ring").Begin("Rho", true);
            stage.Slot(4).Clicked();
            stage.Board.WithKeys = stage.Inventory;
            Assert.That((stage.Page.Press("ESCAPE", HeldKeys.None), stage.Choice != null), Is.EqualTo((false, true)));
        }

        [Test]
        public void TheRightButtonGivesUp()
        {
            KitStage stage = new KitStage().Carry("Ring").Begin("Rho", true);
            Assert.That(stage.Page.Press("MOUSE2", HeldKeys.None), Is.False);
            stage.Slot(4).Clicked();
            stage.Board.WithKeys = stage.Inventory;
            Assert.That(
                (stage.Page.Press("MOUSE2", HeldKeys.None), stage.Machine.Heard()), Is.EqualTo((true, "error")));
            Assert.That((stage.Choice == null, stage.Board.WithKeys == stage.Slot(4)), Is.EqualTo((true, true)));
        }

        [TestCase(20, 20, false, "error")]
        [TestCase(340, 460, false, "error")]
        [TestCase(200, 402, true, "")]
        public void AClickOnNothingGivesUp(int x, int y, bool isOpen, string sound)
        {
            KitStage stage = new KitStage().Carry("Ring").Begin("Rho", true);
            stage.Slot(4).Clicked();
            stage.Click(x, y);
            Assert.That((stage.Choice != null, stage.Machine.Heard()), Is.EqualTo((isOpen, sound)));
        }

        [Test]
        public void TheClickThatOpensTheListDoesNotGiveUp()
        {
            KitStage stage = new KitStage().Carry("Ring").Begin("Rho", true);
            stage.Click(335, 400);
            stage.Frame(1);
            stage.Frame();
            Assert.That((stage.Choice != null, stage.Machine.Heard()), Is.EqualTo((true, "")));
        }

        [Test]
        public void TheLeftButtonStaysFree()
        {
            KitStage stage = new KitStage().Carry("Ring").Begin("Rho", true);
            stage.Slot(4).Clicked();
            Assert.That(stage.Page.Press("MOUSE1", HeldKeys.None), Is.False);
        }

        [Test]
        public void AnotherPageClosesTheListSilently()
        {
            KitStage stage = new KitStage().Carry("Ring").Begin("Rho", true);
            stage.Slot(4).Clicked();
            stage.Page.Hide();
            stage.Page.Show(0);
            Assert.That(
                (stage.Choice, stage.Slot(4) != null, stage.Machine.Heard()), Is.EqualTo(((PickList)null, true, "")));
        }

        [TestCase(0, "Hat", "SelectToEquip(SlotName0)")]
        [TestCase(2, "Hat", "SelectToEquip(SlotName2)")]
        [TestCase(2, "Core", "EquipShieldCellWarning")]
        [TestCase(2, "Core Cell", "SlotWithDescription(SlotName2, Full)")]
        [TestCase(3, "Hat", "SlotWithDescription(SlotName3, Tall)")]
        [TestCase(3, "Belt", "SelectToEquip(SlotName3)")]
        public void TheHelpOfASlotDescribesWhatIsInIt(int slot, string worn, string help) => Assert.That(
            new KitStage().Wear("Rho", worn).Begin("Rho", true).Slot(slot).Help, Is.EqualTo(help));

        // The names beside the slots, as they are painted.
        private static string Slots(KitStage stage) => string.Join(
            " ", stage.Under().Where(one => one.Contains(" 106,")).Select(one => one.Split('\'')[1]));
    }
}
