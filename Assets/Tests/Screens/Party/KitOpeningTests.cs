using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The page as the menu opens and closes, and as it is shown and hidden.</summary>
    public class KitOpeningTests
    {
        [Test]
        public void ItCanAlwaysBeOpenedAndLeft()
        {
            KitStage stage = new KitStage().Begin();
            Assert.That(
                (stage.Page.Name, stage.Page.Help, stage.Page.CanOpen, stage.Page.HidesFoot, stage.Page.LetsPass),
                Is.EqualTo(("Party", "PartyScreenHelp", true, false, false)));
            Assert.That(stage.Page.MayLeave(true, null), Is.True);
        }

        [TestCase("Pie", "movesel3")]
        [TestCase(null, "")]
        public void OpeningListsWhatIsCarried(string carried, string sound)
        {
            var stage = new KitStage();
            if (carried != null)
            {
                stage.Carry(carried);
            }

            stage.Page.Open(stage.Desk);
            Assert.That((stage.Machine.Heard(), stage.Done), Is.EqualTo((sound, "sort")));
            Assert.That(stage.Board.Controls, Is.Empty);
        }

        [Test]
        public void ShowingListsOnceMore()
        {
            KitStage stage = new KitStage().Carry("Pie");
            stage.Page.Open(stage.Desk);
            stage.Machine.Heard();
            stage.Page.Show(0);
            Assert.That(stage.Machine.Heard(), Is.EqualTo("movesel3"));
        }

        [TestCase(1, true, "")]
        [TestCase(2, false, "movesel3")]
        public void TheFirstPartIsTheGear(int item, bool isGear, string sound)
        {
            KitStage stage = new KitStage().Carry("Pie");
            stage.Page.Open(stage.Desk);
            stage.Machine.Heard();
            stage.Page.Show(item);
            Assert.That((stage.Things == null, stage.Machine.Heard()), Is.EqualTo((isGear, sound)));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void AnotherPageInBetweenLeavesThePageAsItWas(int item)
        {
            KitStage stage = new KitStage().Carry("Hat").Begin("Paco", true);
            stage.Page.Hide();
            stage.Page.Show(item);
            Assert.That(stage.Painter.Shown, Is.EqualTo("Paco"));
            Assert.That((stage.Slot(0) != null, stage.Machine.Heard()), Is.EqualTo((true, "")));
        }

        [Test]
        public void ANewMenuBeginsWithTheThingsOfTheParty()
        {
            KitStage stage = new KitStage().Begin("Paco", true);
            stage.Page.Hide();
            stage.Page.Close();
            stage.Begin();
            Assert.That(
                (stage.Things != null, stage.Painter.Shown, stage.Page.First == stage.Hexagon("party")),
                Is.EqualTo((true, "nobody", true)));
        }

        [Test]
        public void ComingBackChoosesTheFirstRow()
        {
            KitStage stage = new KitStage().Carry("Hat, Pie").Begin();
            stage.ComeTo(stage.Things, 1);
            stage.Page.Hide();
            stage.Page.Show(0);
            Assert.That((stage.Things.Chosen, stage.Described), Is.EqualTo((0, "Tall")));
        }

        [Test]
        public void HidingTakesAllAway()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Page.Hide();
            Assert.That((stage.Board.Controls.Count, stage.Painter.Shown), Is.EqualTo((0, "nobody")));
        }

        [Test]
        public void DevicesThatCannotBeUsedComeOffAsTheMenuCloses()
        {
            KitStage stage = new KitStage().Wear("Boots", "Hat Husk").Wear("Paco", "Husk").Wear("Rho", "Lamp").Begin();
            stage.Page.Hide();
            Assert.That(stage.Done, Is.Empty);
            stage.Page.Close();
            Assert.That(stage.Done, Is.EqualTo("off Boots Husk, off Paco Husk"));
        }

        [Test]
        public void TheControlsLieOverEachOtherInTheirOrder()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            Control[] gear = stage.Board.There.ToArray();
            Assert.That(gear.Take(8), Is.EqualTo(
                new[] { "Boots", "Stiletto", "Rho", "Grumpos", "Democratus", "PAL", "Paco", "party" }
                    .Select(stage.Hexagon)));
            Assert.That(gear[8], Is.SameAs(stage.Painter.Shields));
            Assert.That(gear.Skip(9), Is.EqualTo(Enumerable.Range(0, 5).Select(stage.Slot)
                .Concat(new[] { stage.Best, stage.AllOff, stage.Inventory, stage.Gear })));
        }

        [TestCase(120, 226, false)]
        [TestCase(120, 227, true)]
        public void TwoButtonsShareALine(int x, int y, bool isGear)
        {
            KitStage stage = new KitStage().Begin();
            stage.Click(x, y);
            Assert.That(stage.Things == null, Is.EqualTo(isGear));
        }

        [Test]
        public void TheSheetsAreAskedOnlyForAnother()
        {
            KitStage stage = new KitStage().Carry("Ring, Belt").Wear("Rho", "Hat").Begin("Rho", true);
            int shows = stage.Painter.Times.Shows;
            stage.Slot(3).Clicked();
            stage.Start(stage.Choice, 2);
            stage.Best.Clicked();
            stage.AllOff.Clicked();
            stage.Frame();
            Assert.That(stage.Painter.Times, Is.EqualTo((shows, 1)));
        }

        [TestCase("Rho", true, 1)]
        [TestCase("Rho", false, 0)]
        [TestCase(null, true, 0)]
        public void TheFiguresHaveTheirFrames(string chosen, bool isGear, int frames)
        {
            KitStage stage = new KitStage().Begin(chosen, isGear);
            stage.Frame();
            Assert.That(stage.Painter.Times.Frames, Is.EqualTo(frames));
        }
    }
}
