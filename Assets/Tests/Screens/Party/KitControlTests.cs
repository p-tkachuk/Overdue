using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What is there, where it is and what it looks like, and the ways between.</summary>
    public class KitControlTests
    {
        // No way through the page is longer. One that leads round has to end too.
        private const int MOST_STEPS = 10;

        private static readonly Vector4 CYAN = new Vector4(0f, 240f, 255f, 255f) / 255f;

        [TestCase(null, false, "355,40 61,305 105,210 105,226")]
        [TestCase("Rho", false, "355,160 61,305 105,210 105,226")]
        [TestCase(null, true, "105,210 105,226")]
        [TestCase("Rho", true, "363,218 66,290 66,315 66,340 66,365 66,390 234,271 137,271 105,210 105,226")]
        public void OnlyWhatHasAUseIsThere(string chosen, bool isGear, string places)
        {
            KitStage stage = new KitStage().Begin(chosen, isGear);
            Assert.That(
                string.Join(" ", stage.Board.There.Skip(8).Select(one => $"{one.X},{one.Y}")), Is.EqualTo(places));
        }

        [Test]
        public void TheListForASlotIsInPlaceOfTheSlots()
        {
            KitStage stage = new KitStage().Carry("Hat").Begin("Rho", true);
            stage.Slot(3).Clicked();
            Assert.That(
                string.Join(" ", stage.Board.There.Skip(8).Select(one => $"{one.X},{one.Y}")),
                Is.EqualTo("363,218 56,270 105,210 105,226"));
        }

        [Test]
        public void BothListsLookAlike()
        {
            KitStage stage = new KitStage().Carry("Hat").Begin();
            Assert.That(Look(stage.Things), Is.EqualTo("275x405 40,195 _standardthin"));
            stage.Hexagon("Rho").Clicked();
            Assert.That(Look(stage.Things), Is.EqualTo("275x285 40,195 _standardthin"));
            stage.Gear.Clicked();
            stage.Slot(3).Clicked();
            Assert.That(Look(stage.Choice), Is.EqualTo("275x143  _standardthin"));
        }

        [Test]
        public void TheDescriptionIsABoxWithoutAFrame()
        {
            TextBox box = new KitStage().Begin().Description;
            Assert.That(
                (box.Width, box.Rows, box.LineHeight, box.Font, box.Margin, box.HasHangingLines, box.HasFrame),
                Is.EqualTo((265, 4, 17, "_standardthin", 34, true, false)));
            Assert.That(Vector4.Distance(box.TextColor.Value, CYAN), Is.LessThan(0.001f));
        }

        [TestCase(false, "barhi barhi barhi barhi", "bar barmo bardk barhi")]
        [TestCase(true, "bar barmo bardk barhi", "barhi barhi barhi barhi")]
        public void TheButtonOfTheModeIsPressed(bool isGear, string inventory, string gear)
        {
            KitStage stage = new KitStage().Begin("Rho", isGear);
            Assert.That(
                (Pictures(stage.Inventory), Pictures(stage.Gear)), Is.EqualTo((Whole(inventory), Whole(gear))));
        }

        [Test]
        public void TheBarsSayWhatTheyDo()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            Assert.That(
                string.Join(" ", new[] { stage.Inventory, stage.Gear, stage.Best, stage.AllOff }
                    .Select(one => $"{one.Text}/{one.Help}/{one.Font}/{one.Width}x{one.Height}")),
                Is.EqualTo("InventoryMode/SelectInventoryMode/_standardthin/97x16 "
                    + "EquipmentMode/SelectStatusEquipmentMode/_standardthin/97x16 "
                    + "EquipBest/EquipBestHelp/_standardthin/97x16 "
                    + "UnequipAll/UnequipAllOfThisCharactersEquipment/_standardthin/97x16"));
            Assert.That(
                new[] { stage.Best, stage.AllOff }.Select(Pictures), Is.All.EqualTo(Whole("bar barmo bardk barhi")));
        }

        [TestCase(0, "BeatIcon")]
        [TestCase(1, "MysTechIcon")]
        [TestCase(2, "ShieldIcon")]
        [TestCase(3, "AuxIcon")]
        [TestCase(4, "AuxIcon")]
        public void ASlotHasThePictureOfItsKind(int number, string word)
        {
            PushButton slot = new KitStage().Begin("Rho", true).Slot(number);
            string path = "graphics/interface/status/status_" + word;
            Assert.That(
                (slot.Picture, slot.BrightPicture, slot.PressedPicture, slot.IsStretched, slot.Width, slot.Height),
                Is.EqualTo((path + ".tga", path + "_hi.tga", path + "_hi.tga", false, 275, 18)));
        }

        [Test]
        public void TheOtherModeIsChosenWithASound()
        {
            KitStage stage = new KitStage().Begin("Rho");
            stage.Inventory.Clicked();
            Assert.That(stage.Machine.Heard(), Is.Empty);
            stage.Gear.Clicked();
            Assert.That((stage.Machine.Heard(), stage.Things), Is.EqualTo(("select_yes", (PickList)null)));
            int shows = stage.Painter.Times.Shows;
            stage.Gear.Clicked();
            Assert.That((stage.Machine.Heard(), stage.Painter.Times.Shows), Is.EqualTo(("", shows)));
        }

        [Test]
        public void TheOtherModeBeginsAnew()
        {
            KitStage stage = new KitStage().Carry("Pie, Song").Begin("Rho");
            int shows = stage.Painter.Times.Shows;
            stage.ComeTo(stage.Things, 1);
            stage.Gear.Clicked();
            stage.Machine.Heard();
            stage.Inventory.Clicked();
            Assert.That(
                (stage.Things.Chosen, stage.Painter.Times.Shows, stage.Painter.Shown, stage.Machine.Heard()),
                Is.EqualTo((0, shows + 2, "Rho", "movesel3 select_yes")));
        }

        // Each control by its upper left corner. With "-" the way leads out of the page.
        [TestCase(null, false, "party", "226,183 355,40 105,210 105,226 -")]
        [TestCase("Rho", false, "Boots", "194,43 355,160 105,210 105,226 -")]
        [TestCase(null, true, "party", "226,183 105,210 105,226 -")]
        [TestCase("Rho", true, "Boots", "194,43 66,290 363,218 105,210 105,226 -")]
        public void TabLeadsThroughThePage(string chosen, bool isGear, string from, string way)
        {
            KitStage stage = new KitStage().Carry("Pie").Begin(chosen, isGear);
            stage.Board.WithKeys = stage.Hexagon(from);
            string went = $"{stage.Board.WithKeys.X},{stage.Board.WithKeys.Y}";
            for (int step = 0; step < MOST_STEPS && stage.Press("TAB"); step++)
            {
                went += $" {stage.Board.WithKeys.X},{stage.Board.WithKeys.Y}";
            }

            Assert.That(went + " -", Is.EqualTo(way));
        }

        [TestCase(null, false, "105,210 355,40 226,183 -")]
        [TestCase("Paco", false, "105,210 355,160 258,139 -")]
        [TestCase(null, true, "105,210 226,183 -")]
        [TestCase("Paco", true, "105,210 363,218 66,290 258,139 -")]
        public void ShiftAndTabLeadBackToTheChosenHexagon(string chosen, bool isGear, string way)
        {
            KitStage stage = new KitStage().Carry("Pie").Begin(chosen, isGear);
            stage.Board.WithKeys = stage.Page.Last;
            string went = string.Empty;
            for (int step = 0; step < MOST_STEPS && stage.Press("TAB", HeldKeys.Shift); step++)
            {
                went += $"{stage.Board.WithKeys.X},{stage.Board.WithKeys.Y} ";
            }

            Assert.That((went + "-", stage.Page.Last == stage.Gear), Is.EqualTo((way, true)));
            Assert.That(stage.Page.First, Is.SameAs(stage.Hexagon(chosen ?? "party")));
        }

        [Test]
        public void ShieldsThatCannotBeSetArePassedBy()
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Painter.Shields.IsDim = true;
            stage.Board.WithKeys = stage.Slot(4);
            stage.Press("TAB");
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Inventory));
            stage.Press("TAB", HeldKeys.Shift);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slot(0)));
        }

        [TestCase(0, "UPARROW", 4)]
        [TestCase(1, "DOWNARROW", 2)]
        [TestCase(4, "DOWNARROW", 0)]
        public void ArrowsLeadRoundTheSlots(int from, string key, int to)
        {
            KitStage stage = new KitStage().Begin("Rho", true);
            stage.Board.WithKeys = stage.Slot(from);
            stage.Press(key);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slot(to)));
        }

        [Test]
        public void ArrowsLeadBetweenTheModes()
        {
            KitStage stage = new KitStage().Begin();
            stage.Board.WithKeys = stage.Inventory;
            Assert.That((stage.Press("UPARROW"), stage.Press("DOWNARROW")), Is.EqualTo((false, true)));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Gear));
            Assert.That((stage.Press("DOWNARROW"), stage.Press("UPARROW")), Is.EqualTo((false, true)));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Inventory));
        }

        [TestCase("best")]
        [TestCase("off")]
        [TestCase("choice")]
        [TestCase("description")]
        public void FromSomeTabLeadsNowhereAndNotOut(string which)
        {
            KitStage stage = new KitStage().Carry("Hat").Begin("Rho", which != "description");
            if (which == "choice")
            {
                stage.Slot(3).Clicked();
            }

            Control from = which switch
            {
                "best" => stage.Best, "off" => stage.AllOff, "choice" => stage.Choice, _ => stage.Description,
            };
            stage.Board.WithKeys = from;
            Assert.That(
                (stage.Page.Press("TAB", HeldKeys.None), stage.Page.Press("TAB", HeldKeys.Shift)),
                Is.EqualTo((true, true)));
            Assert.That(stage.Board.WithKeys, Is.SameAs(from));
            stage.Board.WithKeys = stage.Inventory;
            Assert.That(stage.Page.Press("TAB", HeldKeys.None), Is.False);
        }

        // Without a picture for the pointer or for a dim button the usual one counts.
        private static string Pictures(PushButton one) => string.Join(" ", new[]
        {
            one.Picture, one.BrightPicture ?? one.Picture, one.DimPicture ?? one.Picture,
            one.PressedPicture ?? one.Picture,
        });

        private static string Whole(string pictures) =>
            string.Join(" ", pictures.Split(' ').Select(one => $"graphics/interface/fatstat/fs_{one}.tga"));

        private static string Look(PickList list)
        {
            Vector4 chosen = list.ChosenColor * 255f;
            Assert.That(Vector4.Distance(chosen, new Vector4(0f, 88f, 95f, 255f)), Is.LessThan(0.1f));
            Assert.That(Vector4.Distance(list.TextColor.Value, CYAN), Is.LessThan(0.001f));
            return $"{list.Width}x{list.Height} {string.Join(",", list.Columns)} {list.Font}";
        }
    }
}
