using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The hexagons with which the player says whom the page is about.</summary>
    public class KitHexagonTests
    {
        private static readonly string[] NAMES =
        {
            "Boots", "Stiletto", "Rho", "Grumpos", "Democratus", "PAL", "Paco", "party",
        };

        // Rho is in the party, Paco is not, and Stiletto is not there.
        [TestCase("Rho", "fs_grn fs_grnhi fs_grnhi fs_grndim")]
        [TestCase("Paco", "fs_reddim fs_redhi fs_redhi fs_reddim")]
        [TestCase("Stiletto", "fs_bluedim fs_bluedim fs_bluedim fs_bluedim")]
        [TestCase("party", "fs_hexpartypln fs_hexpartyhi fs_hexpartyhi fs_hexpartypln")]
        public void ThePicturesSayWhoIsThere(string name, string pictures)
        {
            PushButton one = new KitStage().Begin().Hexagon(name);
            string all = string.Join(" ", new[]
            {
                one.Picture, one.BrightPicture ?? one.Picture, one.PressedPicture ?? one.Picture,
                one.DimPicture ?? one.Picture,
            });
            Assert.That(
                all.Replace("graphics/interface/fatstat/", string.Empty).Replace(".tga", string.Empty),
                Is.EqualTo(pictures));
            Assert.That((one.Width, one.Height, one.IsDim), Is.EqualTo((60, 28, false)));
        }

        [Test]
        public void EachHasItsColour()
        {
            var stage = new KitStage();
            foreach (string name in NAMES.Take(7).Where(one => stage.Party.Find(one) == null))
            {
                stage.Party.Others.Add(new Overdue.Stories.Member(name));
            }

            stage.Begin();
            Assert.That(
                string.Join(" ", NAMES.Take(7).Select(one => stage.Hexagon(one).BrightPicture.Split('/', '.')[3])),
                Is.EqualTo("fs_cyanhi fs_bluehi fs_grnhi fs_whitehi fs_purphi fs_yelhi fs_redhi"));
        }

        [Test]
        public void AClickChoosesAndTheSameAgainDoesNothing()
        {
            KitStage stage = new KitStage().Carry("Pie").Begin();
            stage.Click(270, 150);
            Assert.That((stage.Painter.Shown, stage.Machine.Heard()), Is.EqualTo(("Paco", "movesel3 select_yes")));
            stage.Click(270, 150);
            Assert.That(stage.Machine.Heard(), Is.Empty);
            stage.Click(230, 190);
            Assert.That((stage.Painter.Shown, stage.Machine.Heard()), Is.EqualTo(("nobody", "movesel3 select_yes")));
        }

        [Test]
        public void NobodyIsChosenWhereNobodyIs()
        {
            KitStage stage = new KitStage().Begin("Rho");
            stage.Click(270, 50);
            stage.Press("ENTER");
            Assert.That((stage.Painter.Shown, stage.Machine.Heard()), Is.EqualTo(("Rho", "")));
        }

        [Test]
        public void ComingToOneIsNoChoice()
        {
            KitStage stage = new KitStage().Begin("Rho");
            stage.Board.WithKeys = stage.Hexagon("Rho");
            stage.Press("UPARROW");
            stage.Frame();
            Assert.That(
                (stage.Board.WithKeys == stage.Hexagon("Boots"), stage.Painter.Shown), Is.EqualTo((true, "Rho")));
        }

        [TestCase("Boots", "SelectShopItem(Boots)")]
        [TestCase("Paco", "SelectShopItem(Paco)")]
        [TestCase("party", "SelectTheParty")]
        [TestCase("PAL", null)]
        public void TheHelpSaysWhom(string name, string help) =>
            Assert.That(new KitStage().Begin().Hexagon(name).Help, Is.EqualTo(help));

        // Left, right, up and down; - for nowhere.
        [TestCase(0, "- 1 - 2")]
        [TestCase(1, "0 2 - 3")]
        [TestCase(2, "1 3 0 5")]
        [TestCase(3, "2 4 1 5")]
        [TestCase(4, "3 5 1 6")]
        [TestCase(5, "4 6 3 7")]
        [TestCase(6, "5 7 4 7")]
        [TestCase(7, "6 - 6 -")]
        public void TheArrowsLeadFromOneToAnother(int from, string to)
        {
            KitStage stage = new KitStage().Begin();
            string[] went = new[] { "LEFTARROW", "RIGHTARROW", "UPARROW", "DOWNARROW" }.Select(key =>
            {
                stage.Board.WithKeys = stage.Hexagon(NAMES[from]);
                return stage.Press(key)
                    ? NAMES.TakeWhile(one => stage.Hexagon(one) != stage.Board.WithKeys).Count().ToString() : "-";
            }).ToArray();
            Assert.That(string.Join(" ", went), Is.EqualTo(to));
        }

        [Test]
        public void ChoosingClosesTheListForASlot()
        {
            KitStage stage = new KitStage().Carry("Hat").Begin("Rho", true);
            stage.Slot(3).Clicked();
            stage.ComeTo(stage.Choice, 1);
            stage.Machine.Heard();
            stage.Click(200, 50);
            Assert.That(
                (stage.Choice, stage.Slot(0) != null, stage.Painter.Shown, stage.Machine.Heard()),
                Is.EqualTo(((PickList)null, true, "Boots", "select_yes")));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Hexagon("Boots")));
        }
    }
}
