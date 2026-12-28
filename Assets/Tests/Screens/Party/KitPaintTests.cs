using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What is painted under and over the controls. A letter is 5 wide, in the headline 7.</summary>
    public class KitPaintTests
    {
        private const string BOX = "black 56,270 275x153";

        [Test]
        public void TheFacesLieOverTheControls()
        {
            KitStage stage = new KitStage().Begin();
            Assert.That(string.Join("; ", stage.Painter.Read(stage.Page.PaintOver)), Is.EqualTo(
                "fs_bootsnorm 192,25; fs_blank 256,25; fs_rhonorm 160,73; fs_blank 224,73; fs_blank 288,73; "
                + "fs_blank 192,121; fs_pacodim 256,121"));
        }

        [TestCase("Boots", "fs_bootsdim")]
        [TestCase("Stiletto", "fs_stilldim")]
        [TestCase("Rho", "fs_rhodim")]
        [TestCase("Grumpos", "fs_grumpdim")]
        [TestCase("Democratus", "fs_democdim")]
        [TestCase("PAL", "fs_paldim")]
        [TestCase("Paco", "fs_pacodim")]
        public void EachHasAFace(string name, string face)
        {
            var stage = new KitStage();
            stage.Party.Members.Clear();
            stage.Party.Others.Clear();
            stage.Party.Others.Add(new Overdue.Stories.Member(name));
            stage.Begin();
            Assert.That(
                stage.Painter.Read(stage.Page.PaintOver).Single(one => !one.StartsWith("fs_blank")).Split(' ')[0],
                Is.EqualTo(face));
        }

        [TestCase(null, "192,25 256,25 160,73 224,73 288,73 192,121 256,121 224,169!")]
        [TestCase("Rho", "192,25 256,25 160,73! 224,73 288,73 192,121 256,121 224,169")]
        public void TheChosenHexagonIsBright(string chosen, string places)
        {
            string[] first = new KitStage().Begin(chosen).Under().Take(8).ToArray();
            Assert.That(
                string.Join(" ", first.Select(one => one.Replace("fs_hexbkgrnd ", string.Empty))
                    .Select(one => one.StartsWith("fs_hexbkghi ") ? one.Split(' ')[1] + "!" : one)),
                Is.EqualTo(places));
        }

        [TestCase(null, "large 'Party' 595,4 cyan")]
        [TestCase("Rho", "large 'LeaderTitle(Rho)' 518,4 cyan")]
        [TestCase("Boots", "large 'ActiveTitle(Boots)' 504,4 cyan")]
        [TestCase("Paco", "large 'InactiveTitle(Paco)' 497,4 cyan")]
        public void TheHeadlineSaysWhoItIs(string chosen, string line) =>
            Assert.That(new KitStage().Begin(chosen).Under()[8], Is.EqualTo(line));

        [TestCase(null, false)]
        [TestCase("Rho", false)]
        [TestCase(null, true)]
        [TestCase("Rho", true)]
        public void WithoutFontsOnlyTheWordsAreMissing(string chosen, bool isGear)
        {
            string[] whole = new KitStage().Carry("Ring, Pie").Begin(chosen, isGear).Under();
            KitStage stage = new KitStage().Carry("Ring, Pie");
            stage.Painter.HasFonts = false;
            Assert.That(
                stage.Begin(chosen, isGear).Under(),
                Is.EqualTo(whole.Where(one => !one.StartsWith("small") && !one.StartsWith("large"))));
        }

        [Test]
        public void TheThingsOfTheParty()
        {
            KitStage stage = new KitStage().Carry("Ring, Pie").Begin();
            stage.Board.WithKeys = stage.Things;
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                "black 355,40 275x405", "panel 'PartyInventory' 355,40 275x405 lit", BOX,
                "panel 'ItemInfo' 56,270 275x153", "small 'Pie' 61,272 white cut 265",
            }));
            stage.ComeTo(stage.Things, 1);
            Assert.That(stage.Under().Skip(13), Is.EqualTo(new[]
            {
                "small 'Ring' 61,272 white cut 265", "small 'EquipToUse(SlotName3)' 61,282 white cut 265",
            }));
        }

        [TestCase("Stick", "SlotName0")]
        [TestCase("Core", "SlotName1")]
        [TestCase("Cell", "SlotName2")]
        public void GearIsToBeWorn(string thing, string slot) => Assert.That(
            new KitStage().Carry(thing).Begin().Under().Last(),
            Is.EqualTo($"small 'EquipToUse({slot})' 61,282 white cut 265"));

        [Test]
        public void TheThingsOfAMember()
        {
            KitStage stage = new KitStage().Carry("Pie").Begin("Paco");
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                "black 355,160 275x285", "panel 'InventoryFor(Paco)' 355,160 275x285", BOX,
                "panel 'UseItem' 56,270 275x153", "small 'Pie' 61,272 white cut 265", "gauges 146,383 Paco", "skills",
            }));
        }

        [TestCase(null, "small 'NoItemSelected' 158,342 white; small 'NoItems' 475,241 white")]
        [TestCase("Rho", "small 'NoItemSelected' 158,342 white; small 'NoItems' 475,301 white; skills")]
        public void AnEmptyListSaysSo(string chosen, string lines) =>
            Assert.That(string.Join("; ", new KitStage().Begin(chosen).Under().Skip(13)), Is.EqualTo(lines));

        [Test]
        public void TheGearOfAMember()
        {
            KitStage stage = new KitStage().Carry("Ring").Wear("Rho", "Stick Hat").Begin("Rho", true);
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                BOX, "panel 'CurrentEquipment' 56,270 275x153", "small 'Stick' 106,292 cyan cut 230",
                "small '--' 106,317 cyan cut 230", "small '--' 106,342 cyan cut 230",
                "small 'Hat' 106,367 cyan cut 230", "small '--' 106,392 cyan cut 230", "figures", "skills",
            }));
            stage.Slot(3).Clicked();
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                BOX, "panel 'AvailableEquipment' 56,270 275x153", "figures", "skills",
            }));
        }

        [Test]
        public void TheParty()
        {
            var stage = new KitStage();
            stage.Desk.Story.Played = 65_900;
            stage.Party.Money = 1234;
            stage.Desk.Story.Variables.Set("current_planet", 3.7);
            stage.Desk.Story.Variables.Set("MapLoadDestination$", "The Pit:\nNorth");
            stage.Begin(null, true);
            stage.Desk.Story.Variables.Set("MapLoadDestination$", "Elsewhere");
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                "party", BOX, "panel 'PartyInfo' 56,270 275x153",
                "small 'TimeElapsed' 61,275 cyan cut 117", "small '1:05' 180,275 cyan",
                "small 'PartyCashLabel' 61,288 cyan cut 117", "small '$1234' 180,288 cyan",
                "small 'PlanetLabel' 61,301 cyan cut 117", "small 'Sunder' 180,301 cyan",
                "small 'AreaLabel' 61,314 cyan cut 117", "small 'The Pit:' 180,314 cyan cut 149",
                "small 'North' 180,327 cyan cut 149",
            }));
        }

        [TestCase(0, "0:00")]
        [TestCase(3_599_999, "59:59")]
        [TestCase(3_600_000, "1:00:00")]
        [TestCase(86_399_000, "23:59:59")]
        [TestCase(86_461_000, "DaysAndMinutes(1, 1, 1)")]
        [TestCase(180_123_000, "DaysAndHours(2, 2, 2, 3)")]
        public void TheTimeThatWasPlayed(long played, string time)
        {
            var stage = new KitStage();
            stage.Desk.Story.Played = played;
            Assert.That(Value(stage, 275), Is.EqualTo(time));
        }

        [TestCase(1, "Anachronox")]
        [TestCase(2, "Sender Station")]
        [TestCase(4, "Democratus")]
        [TestCase(5, "Verilent Hive")]
        [TestCase(6, "Hephaestus")]
        [TestCase(7, "Krapton")]
        [TestCase(8, "Whitendon")]
        [TestCase(9, "Limbus")]
        [TestCase(20, "Commiteon")]
        [TestCase(21, "Doren")]
        [TestCase(22, "Tensil")]
        [TestCase(23, "Ballotine")]
        [TestCase(0, "UnknownArea")]
        [TestCase(10, "UnknownArea")]
        public void ThePlanetOfTheParty(int number, string name)
        {
            var stage = new KitStage();
            stage.Desk.Story.Variables.Set("current_planet", number);
            Assert.That(Value(stage, 301), Is.EqualTo(name));
        }

        [TestCase(null, "")]
        [TestCase("One", "One")]
        [TestCase("One\\nTwo\\NThree\nFour", "One/Two/Three/Four")]
        [TestCase("\nOne\n\n\\n \nTwo\\", "One/ /Two\\")]
        [TestCase("1\n2\n3\n4\n5\n6", "1/2/3/4/5")]
        public void TheAreaHasUpToFiveLines(string text, string lines)
        {
            var stage = new KitStage();
            stage.Desk.Story.Variables.Set("MapLoadDestination$", text);
            string[] all = stage.Begin(null, true).Under().Where(one => one.EndsWith("cut 149")).ToArray();
            Assert.That(string.Join("/", all.Select(one => one.Split('\'')[1])), Is.EqualTo(lines));
        }

        // What stands at the right in a row of the box.
        private static string Value(KitStage stage, int top) =>
            stage.Begin(null, true).Under().Single(one => one.Contains($" 180,{top} ")).Split('\'')[1];
    }
}
