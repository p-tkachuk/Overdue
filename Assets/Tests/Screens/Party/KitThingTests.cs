using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The list of what the party carries, and using things.</summary>
    public class KitThingTests
    {
        [Test]
        public void WithoutAMemberAllIsThereAndNothingIsDim()
        {
            KitStage stage = new KitStage().Carry("Tea 2, Pie, Core, Map").Begin();
            Assert.That(KitStage.RowsOf(stage.Things), Is.EqualTo("1|Core 1|Map 1|Pie 2|Tea"));
        }

        [Test]
        public void WithAMemberThereIsWhatHeCanUse()
        {
            KitStage stage = new KitStage().Carry("Tea 2, Pie, Core, Map");
            stage.Rules.Record("Core", "type=item use=now for=Paco");
            stage.Begin("Rho");
            Assert.That(KitStage.RowsOf(stage.Things), Is.EqualTo("1|Pie !2|Tea"));
            stage.Hexagon("Paco").Clicked();
            Assert.That(KitStage.RowsOf(stage.Things), Is.EqualTo("1|Core 1|Pie !2|Tea"));
        }

        [Test]
        public void ThingsOfOneNameShareARow()
        {
            KitStage stage = new KitStage().Carry("Pie 2, Cake 3, Lamp, Lamp, Core, Core, Hat");
            stage.Rules.Record("Cake", "type=item shown=PIE");
            stage.Begin();
            Assert.That(KitStage.RowsOf(stage.Things), Is.EqualTo("1|Core 1|Core 1|Hat 2|Lamp 5|Pie"));
        }

        [Test]
        public void ARowThatIsComeToIsDescribed()
        {
            KitStage stage = new KitStage().Carry("Pie, Tea").Begin();
            stage.Desk.Say("Old", 5f);
            Assert.That(stage.Described, Is.EqualTo("Round"));
            stage.Description.Top = 3;
            stage.ComeTo(stage.Things, 1);
            Assert.That(
                (stage.Described, stage.Description.Top, stage.Desk.Notice, stage.Machine.Heard()),
                Is.EqualTo(("NoDescriptionAvailable", 0, (string)null, "movesel3")));
        }

        [Test]
        public void ARowThatIsStartedWithoutComingToItIsDescribed()
        {
            KitStage stage = new KitStage().Carry("Pie, Song").Begin();
            stage.Start(stage.Things, 1);
            Assert.That(
                (stage.Described, stage.Things.Help, stage.Machine.Heard()),
                Is.EqualTo(("Loud", "BrowseInventory", "")));
        }

        [Test]
        public void AnotherFillingBeginsAtTheTop()
        {
            KitStage stage = new KitStage().Carry("Pie, Song").Begin();
            stage.ComeTo(stage.Things, 1);
            stage.Things.Top = 1;
            stage.Desk.Say("Old", 5f);
            stage.Hexagon("Rho").Clicked();
            Assert.That(
                (stage.Things.Chosen, stage.Things.Top, stage.Described, stage.Desk.Notice),
                Is.EqualTo((0, 0, "Round", (string)null)));
        }

        [Test]
        public void AnEmptyListIsSilentAndSaysNothing()
        {
            KitStage stage = new KitStage().Carry("Hat").Begin();
            stage.Hexagon("Rho").Clicked();
            Assert.That(
                (stage.Things.Rows.Count, stage.Described, stage.Machine.Heard()), Is.EqualTo((0, "", "select_yes")));
            Assert.That(stage.Things.Help, Is.EqualTo("SelectItemForMember"));
        }

        [Test]
        public void AStartedRowIsUsed()
        {
            KitStage stage = new KitStage().Carry("Pie 2, Song").Begin("Rho");
            stage.Desk.Say("Old", 5f);
            stage.Things.Top = 1;
            stage.Start(stage.Things, 0);
            Assert.That(stage.Done, Is.EqualTo("use Rho Pie, sort"));
            Assert.That(
                (KitStage.RowsOf(stage.Things), stage.Things.Chosen, stage.Things.Top),
                Is.EqualTo(("1|Pie 1|Song", 0, 0)));
            Assert.That(
                (stage.Desk.Notice, stage.Machine.Heard()), Is.EqualTo(((string)null, "chng_good movesel3")));
        }

        [Test]
        public void TheRowOfWhatWasUsedStaysChosenWhileThereIsSome()
        {
            KitStage stage = new KitStage().Carry("Pie, Song 2").Begin("Rho");
            stage.Machine.Runs = _ => stage.Carry("Cake");
            stage.Rules.Record("Cake", "type=item use=now desc=Sweet");
            stage.Start(stage.Things, 1);
            Assert.That(
                (KitStage.RowsOf(stage.Things), stage.Things.Chosen, stage.Described),
                Is.EqualTo(("1|Cake 1|Pie 1|Song", 2, "Loud")));
            stage.Start(stage.Things, 2);
            Assert.That((stage.Things.Chosen, stage.Described), Is.EqualTo((0, "Sweet")));
        }

        [Test]
        public void ADialogKnowsWhoUsesTheThing()
        {
            KitStage stage = new KitStage().Carry("Pie, Song").Begin("Paco");
            string ran = string.Empty;
            stage.Machine.Runs = entry => ran += $"{entry} {stage.Desk.Story.Variables.Text("ANOX_ITEM_USER$")}";
            stage.Start(stage.Things, 0);
            Assert.That((ran, stage.Desk.Story.Variables.Text("ANOX_ITEM_USER$")), Is.EqualTo(("", (string)null)));
            stage.Start(stage.Things, 0);
            Assert.That(ran, Is.EqualTo("7:1 Paco"));
        }

        [TestCase(null, 0)]
        [TestCase("Rho", 1)]
        public void WhatCannotBeUsedNowOnlyTakesTheNoticeBack(string chosen, int row)
        {
            KitStage stage = new KitStage().Carry("Pie, Tea").Begin(chosen);
            stage.Things.Chosen = row;
            stage.Desk.Say("Old", 5f);
            stage.Board.WithKeys = stage.Things;
            stage.Press("ENTER");
            Assert.That(
                (stage.Desk.Notice, stage.Machine.Heard(), stage.Done), Is.EqualTo(((string)null, "", "")));
        }

        [TestCase(null, "Pie", "BrowseInventoryHotkeys")]
        [TestCase(null, "Song", "BrowseInventory")]
        [TestCase(null, "Potion", "BrowseInventory")]
        [TestCase("Rho", "Pie", "SelectItemForMemberHotkeys")]
        [TestCase("Rho", "Song", "SelectItemForMember")]
        public void TheHelpGoesByTheChosenThing(string chosen, string thing, string help)
        {
            // The potion is no item, though it has an effect.
            KitStage stage = new KitStage().Carry("Axe, " + thing);
            stage.Rules.Record("Axe", "type=weapon use=now");
            stage.Rules.Record("Potion", "type=aux effect=1");
            stage.Begin(chosen);
            stage.ComeTo(stage.Things, 1);
            Assert.That(stage.Things.Help, Is.EqualTo(help));
        }

        [TestCase("Pie", "0", HeldKeys.Control, true, "movesel3")]
        [TestCase("Pie", "9", HeldKeys.Control | HeldKeys.Shift, true, "movesel3")]
        [TestCase("Song", "1", HeldKeys.Control, true, "")]
        [TestCase("Pie", "1", HeldKeys.None, false, "")]
        [TestCase("Pie", "x", HeldKeys.Control, false, "")]
        public void ControlAndADigitAreForThePage(string thing, string key, HeldKeys held, bool isTaken, string sound)
        {
            KitStage stage = new KitStage().Carry("Axe, " + thing);
            stage.Rules.Record("Axe", "type=weapon");
            stage.Begin();
            stage.ComeTo(stage.Things, 1);
            stage.Machine.Heard();
            Assert.That(
                (stage.Page.Press(key, held), stage.Machine.Heard(), stage.Things.Chosen),
                Is.EqualTo((isTaken, sound, 1)));
        }

        [TestCase(null, false)]
        [TestCase("Rho", true)]
        public void ADigitIsFreeWhereNoRowIsChosen(string chosen, bool isGear) => Assert.That(
            new KitStage().Begin(chosen, isGear).Page.Press("1", HeldKeys.Control), Is.False);

        [Test]
        public void TheOrderOfTheThingsIsForEverybody()
        {
            KitStage stage = new KitStage().Carry("Tea, Pie").Begin();
            Assert.That(stage.Party.Things.Select(one => one.Name), Is.EqualTo(new[] { "Pie", "Tea" }));
        }
    }
}
