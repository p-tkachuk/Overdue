using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How the pages behind a battle look.</summary>
    public class ResultPaintTests
    {
        private const string PLACE = "graphics/interface/battle/";

        private ResultStage stage;

        [SetUp]
        public void Prepare() => stage = new ResultStage();

        private string[] Paint(float after, int experience = 100)
        {
            stage.Open(experience);
            stage.Wait(after);
            return stage.Paint();
        }

        // Without the folder, which every picture has.
        private static string[] Short(string[] painted) =>
            painted.Select(one => one.Replace(PLACE, string.Empty)).ToArray();

        [Test]
        public void ThisIsAllThatIsSeenOfOne()
        {
            stage = new ResultStage(1);
            Assert.That(Short(Paint(1f)), Is.EqualTo(new[]
            {
                "over all 0 0 0 1.00",
                "booty_batlend.tga 50,5",
                "booty_battile.tga 178,5",
                "booty_battile.tga 242,5",
                "booty_battile.tga 306,5",
                "booty_battile.tga 370,5",
                "shopbig \"BattleBooty\" 220,27",
                "booty_batlend.tga 434,5 mirrored",
                "booty_itemend.tga 50,350",
                "booty_itemtile.tga 178,350",
                "booty_itemtile.tga 242,350",
                "booty_itemtile.tga 306,350",
                "booty_itemtile.tga 370,350",
                "booty_itemend.tga 434,350 mirrored",
                "booty_charplate.tga 75,80",
                "character_vex_booty.tga 107,118",
                "_battle \"Vex\" 107,196 1 1 0 1.00",
                "_battle \"BootyLevel 2\" 112,220",
                "_battle \"BootyXp 1600\" 112,234",
                "_battle \"XpGain\" 112,260 1 1 0 1.00",
                "_battle \"100\" 112,274",
                "_battle \"Next\" 112,300 1 1 0 1.00",
                "_battle \"400\" 112,314",
                "_battle \"ExperienceEarned\" 179,365 1 1 0 1.00",
                "_battle \"GainsXp Vex 100\" 187,381",
            }));
        }

        [Test]
        public void EveryWordIsAskedFor()
        {
            stage.Drop(5, "Rope");
            Paint(1f);
            stage.Results.Press(ResultStage.CLICK);
            stage.Paint();
            Assert.That(stage.Asked, Is.EquivalentTo(new[]
            {
                "BattleBooty", "BootyLevel", "BootyXp", "XpGain", "Next", "ExperienceEarned", "GainsXp",
                "GainsXpLevelUp", "ItemsFound", "Bucks",
            }));
        }

        [Test]
        public void EverybodyHasAPlateAndTheTextIsThereAsOften()
        {
            string[] painted = Short(Paint(1f));
            Assert.That(
                painted.Where(one => one.StartsWith("booty_charplate") || one.StartsWith("character")),
                Is.EqualTo(new[]
                {
                    "booty_charplate.tga 75,80", "character_vex_booty.tga 107,118", "booty_charplate.tga 248,80",
                    "character_oda_booty.tga 280,118", "booty_charplate.tga 421,80", "character_tam_booty.tga 453,118",
                }));
            Assert.That(painted, Does.Contain("_battle \"BootyLevel 2\" 285,220"));
            Assert.That(painted, Does.Contain("_battle \"BootyLevel 4\" 458,220"));
            Assert.That(painted, Does.Contain("_battle \"950\" 458,314"));
            foreach (string line in new[]
            {
                "_battle \"ExperienceEarned\" 179,365 1 1 0 1.00", "_battle \"GainsXp Vex 100\" 187,381",
                "_battle \"GainsXpLevelUp Oda 100\" 187,396", "_battle \"GainsXpLevelUp Tam 100\" 187,411",
            })
            {
                Assert.That(painted.Count(one => one == line), Is.EqualTo(3), line);
            }
        }

        // Half of the time gives sin 45 degrees of the way: 393.93, 243.41 and 69.31.
        [TestCase(0f, "50,500", "650,80", "1162,80")]
        [TestCase(0.2f, "50,393", "243,80", "637,80")]
        [TestCase(0.4f, "50,350", "75,80", "421,80")]
        public void ThePanelAndThePlatesSlide(float after, string panel, string first, string last)
        {
            string[] painted = Short(Paint(after));
            Assert.That(painted, Does.Contain("booty_itemend.tga " + panel));
            string[] plates = painted.Where(one => one.StartsWith("booty_charplate")).ToArray();
            Assert.That(plates[0], Is.EqualTo("booty_charplate.tga " + first));
            Assert.That(plates[2], Is.EqualTo("booty_charplate.tga " + last));
        }

        [Test]
        public void OpenedAnewTheySlideAnew()
        {
            stage.Wait(1f);
            Paint(1f);
            Assert.That(Short(Paint(0f)), Does.Contain("booty_itemend.tga 50,500"));
        }

        [Test]
        public void WhatStandsOnThemSlidesWithThem()
        {
            string[] painted = Short(Paint(0.2f));
            Assert.That(painted, Does.Contain("_battle \"Vex\" 275,196 1 1 0 1.00"));
            Assert.That(painted, Does.Contain("_battle \"ExperienceEarned\" 179,408 1 1 0 1.00"));
            Assert.That(painted, Does.Contain("booty_itemend.tga 434,393 mirrored"));
        }

        [TestCase(0f, "0.00", "0.00")]
        [TestCase(0.45f, "0.25", "0.50")]
        [TestCase(0.72f, "0.64", "0.80")]
        public void FiguresAndLinesFadeIn(float after, string figure, string line)
        {
            string[] painted = Short(Paint(after));
            string level = painted.First(one => one.Contains("BootyLevel 2"));
            Assert.That(level, Does.EndWith(" 1 1 1 " + figure));
            Assert.That(painted.First(one => one.Contains("BootyXp 1600")), Does.EndWith(" 1 1 1 " + figure));
            Assert.That(painted.First(one => one.Contains("\"100\"")), Does.EndWith(" 1 1 1 " + figure));
            Assert.That(painted.First(one => one.Contains("\"400\"")), Does.EndWith(" 1 1 1 " + figure));
            Assert.That(painted.First(one => one.Contains("GainsXp Vex")), Does.EndWith(" 1 1 1 " + line));
        }

        [Test]
        public void WithAPageOnlyItsLinesFadeInAnew()
        {
            stage.Drop(0, "Rope");
            Paint(0.45f);
            stage.Results.Press(ResultStage.CLICK);
            stage.Wait(0.27f);
            string[] painted = Short(stage.Paint());
            Assert.That(painted.First(one => one.Contains("1 Rope")), Does.EndWith(" 1 1 1 0.30"));
            Assert.That(painted.First(one => one.Contains("BootyLevel 2")), Does.EndWith(" 1 1 1 0.64"));
            Assert.That(painted, Does.Contain("booty_charplate.tga 75,80"));
        }

        [TestCase(998498, "BootyXp 999998")]
        [TestCase(998499, "999999")]
        public void AGreatExperienceStandsAlone(int gain, string text) =>
            Assert.That(Short(Paint(1f, gain)), Does.Contain($"_battle \"{text}\" 112,234"));

        // In a wide window: the plates slide in from there.
        [Test]
        public void BesideTheScreenAreOnlyTheBlackAndThePlates()
        {
            stage = new ResultStage(1);
            string[] painted = Short(Paint(0.05f));
            var cutouts = new List<Cutout>();
            stage.Results.Paint(cutouts);
            string[] free = painted.Where((_, at) => cutouts[at].IsFree).ToArray();

            Assert.That(free.Length, Is.EqualTo(10));
            Assert.That(free[0], Is.EqualTo("over all 0 0 0 1.00"));
            Assert.That(free[1], Does.StartWith("booty_charplate.tga "));
            Assert.That(free[2], Does.StartWith("character_vex_booty.tga "));
            Assert.That(free.Skip(3), Is.All.StartsWith("_battle "));
        }

        [Test]
        public void WhatIsMissingIsLeftOut()
        {
            stage = new ResultStage(1);
            foreach (string name in new[] { "booty_batlend.tga", "character_vex_booty.tga", "booty_itemend.tga" })
            {
                stage.Painter.Missing.Add(PLACE + name);
            }

            stage.Painter.Missing.Add("shopbig");
            string[] painted = Short(Paint(1f));
            Assert.That(painted.Take(3), Is.EqualTo(new[]
            {
                "over all 0 0 0 1.00", "booty_battile.tga 178,5", "booty_battile.tga 242,5",
            }));
            Assert.That(painted.Length, Is.EqualTo(19));
            stage.Painter.Missing.Add("_battle");
            Assert.That(stage.Paint().Length, Is.EqualTo(10));
        }

        [Test]
        public void WhileNothingIsOpenNothingIsPainted()
        {
            Assert.That(stage.Paint(), Is.Empty);
            Paint(1f);
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Paint(), Is.Empty);
        }
    }
}
