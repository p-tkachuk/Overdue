using NUnit.Framework;
using Overdue.Battles;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The list of MysTech, which shows the rows of a device or the powers of one of them.</summary>
    [TestFixture]
    public sealed class ChoiceMystechTests
    {
        private const string ROWS = "MystechFunctionList 10,355 200x48|Spark|Mist|[Dust]";
        private const string POWERS = "MystechLevelList 10,355 200x48|[x4]|[x2]|x1";

        private ChoiceStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ChoiceStage();
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellRows.Add(new SpellRow(1, "Mist", true));
            stage.Data.SpellRows.Add(new SpellRow(2, "Dust", false));
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(8, 40), ChoiceData.Power(6, 30) };
            stage.Data.SpellPowers[1] = new[]
            {
                ChoiceData.Power(4, 20, SpellLack.Harmony), ChoiceData.Power(2, 10, SpellLack.Nrg),
                ChoiceData.Power(1, 5),
            };
            stage.Begin();
        }

        [Test]
        public void ADeviceShowsItsRowsAndThenTheirPowers()
        {
            stage.Order(4);
            Assert.That(stage.Shown, Is.EqualTo(ROWS));
            stage.ClickRow(2, 3);
            Assert.That(stage.Shown, Is.EqualTo(POWERS));
            stage.ClickRow(3, 3);
            Assert.That(stage.Heard, Is.EqualTo("select"));
            Assert.That(stage.Choice.IsAiming, Is.True);
            stage.Click(18, 370);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Mystech Oda Gnaw row 1 times 1"));
        }

        [TestCase(1)]
        [TestCase(0)]
        public void WithOneRowOrNoneItsPowersComeAtOnce(int rows)
        {
            stage.Data.SpellRows.RemoveRange(rows, 3 - rows);
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(8, 40) };
            stage.Order(4);
            Assert.That(stage.Shown, Is.EqualTo("MystechLevelList 10,379 200x24|x8"));
            stage.Press("1 ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Mystech Oda Gnaw row 0 times 8"));
        }

        [Test]
        public void NumbersTakeRowsAndPowersThatLackSomethingToo()
        {
            stage.Order(4);
            stage.Press("3 4 0");
            Assert.That(stage.Shown, Is.EqualTo(ROWS), "a dim row, and none");
            stage.Press("2");
            Assert.That(stage.Shown, Is.EqualTo(POWERS));
            stage.Press("4");
            Assert.That(stage.Shown, Is.EqualTo(POWERS), "no such power");
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Mystech Oda Gnaw row 1 times 4"));
            Assert.That(stage.Heard, Is.EqualTo("select, select"));
        }

        [TestCase(1, "MystechLevelList")]
        [TestCase(2, "MystechFunctionList")]
        public void SomebodyWithoutADeviceBehindHimKeepsTheRowsFromBeingTaken(int members, string shown)
        {
            ChoiceStage former = stage;
            stage = new ChoiceStage(members: members);
            stage.Data.SpellRows.AddRange(former.Data.SpellRows);
            stage.Data.SpellPowers[1] = former.Data.SpellPowers[1];
            stage.Begin();
            stage.Press("4");
            Assert.That(stage.Shown, Does.StartWith("MystechFunctionList"));
            stage.Click(300, 372);
            Assert.That(stage.Shown, Does.StartWith(shown));
        }

        [Test]
        public void ItsNumberShowsTheListAsItWasLeft()
        {
            stage.Order(4);
            stage.ClickRow(2, 3);
            stage.PointAway();
            stage.Press("TAB 4");
            Assert.That(stage.Shown, Is.EqualTo(POWERS));
            stage.Press("2 ENTER");
            Assert.That(stage.Asked, Does.EndWith("Mystech Oda Gnaw row 0 times 6"), "but it is the first row now");
        }

        [Test]
        public void AfterGoingBackANumberIsAPowerThoughRowsAreShown()
        {
            stage.Press("4 TAB 4");
            Assert.That(stage.Shown, Is.EqualTo(ROWS));
            stage.PointAtRow(2, 3);
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseMystechDevice, Oda, the Charm"));
            Assert.That(stage.Cost, Is.EqualTo("0 30 40"));
            stage.Press("2 ENTER");
            Assert.That(stage.Asked, Does.EndWith("Mystech Oda Gnaw row 0 times 6"));
        }

        [Test]
        public void TheNumberOfARowSaysNothing()
        {
            stage.Order(4);
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.Press("2");
            Assert.That(stage.Shown, Is.EqualTo(POWERS));
            Assert.That(stage.Choice.Help, Is.Empty, "as the click on the command has left it");
            stage.Press("3");
            Assert.That(stage.Choice.Help, Is.EqualTo("UseMystechDeviceOnEnemy, Oda, the Charm, Gnaw"));
        }

        [Test]
        public void ARowThatIsStillAskedForGivesPowersInTheNextBattle()
        {
            stage.EndAndBegin();
            stage.Press("4");
            Assert.That(stage.Shown, Is.EqualTo("MystechLevelList 10,367 200x36|x8|x6"));
            stage.Press("TAB");
            stage.EndAndBegin();
            stage.Press("4");
            Assert.That(stage.Shown, Is.EqualTo(ROWS));
        }

        [Test]
        public void TheCostOfAPowerStaysWhileARowIsAskedFor()
        {
            stage.Order(4);
            stage.ClickRow(2, 3);
            stage.ClickRow(3, 3);
            stage.PointAway();
            stage.Press("TAB 5");
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"), "only the list of MysTech has it");
            stage.Press("TAB");
            stage.Order(4);
            Assert.That(stage.Shown, Is.EqualTo(ROWS));
            Assert.That(stage.Cost, Is.EqualTo("0 5 20"));
            stage.PointAtRow(1, 3);
            stage.PointAway();
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectMystechFunction, Oda"));
            Assert.That(stage.Cost, Is.EqualTo("0 5 20"));
        }

        [Test]
        public void NothingIsSaidWhenThePowerUnderThePointerIsNoMore()
        {
            stage.Order(4);
            stage.ClickRow(2, 3);
            stage.PointAtRow(3, 3);
            stage.Data.SpellPowers[1] = new[] { ChoiceData.Power(4, 20) };
            stage.Frame();
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseMystechDevice, Oda, the Charm"));
            Assert.That(stage.Cost, Is.EqualTo("0 5 20"));
            stage.PointAtRow(2, 3);
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectMystechLevel, Oda"));
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheCostIsSeenForOneWithoutAListToo(bool hasDevice)
        {
            if (hasDevice)
            {
                stage.Tam.Member.Worn.Add(new Thing("Bangle"));
                stage.Begin();
            }

            stage.Order(4);
            stage.ClickRow(2, 3);
            stage.PointAtRow(3, 3);
            stage.Press("TAB");
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(stage.Cost, Is.EqualTo("0 0 0"));
            stage.Press("4");
            Assert.That(stage.Asked, Does.EndWith("for Tam"));
            Assert.That(stage.Shown, Is.Empty);
            Assert.That(stage.Cost, Is.EqualTo("0 5 20"));
        }

        [Test]
        public void NoRowIsChosenAnyMoreWhenATurnIs()
        {
            stage.Order(4);
            stage.ClickRow(2, 3);
            stage.Press("1 ENTER");
            stage.Oda.Gauge = 1f;
            stage.Tam.Gauge = 0f;
            stage.Frame();
            stage.Press("4 2 ENTER");
            Assert.That(stage.Asked, Is.EqualTo(
                "for Oda, Mystech Oda Gnaw row 1 times 4, for Oda, Mystech Oda Gnaw row 0 times 6"));
        }

        [Test]
        public void TheRowAtThisPlaceIsTakenWhereverItsTextIsAmongTheLastRows()
        {
            stage.Tam.Member.Worn.Add(new Thing("Bangle"));
            stage.Data.BangleRows.Insert(0, new SpellRow(0, "Mist", true));
            stage.Press("4 TAB");
            stage.Begin();
            stage.Press("4");
            Assert.That(stage.Shown, Is.EqualTo(ROWS));
            stage.ClickRow(1, 3);
            Assert.That(stage.Shown, Is.EqualTo(ROWS.Replace("Spark", "Spark*")), "Tam's rows are the last: no Spark");
            stage.ClickRow(2, 3);
            Assert.That(stage.Shown, Is.EqualTo(POWERS));
        }

        [Test]
        public void AClickOnAPowerGoesByTheListAndNotByWhatItLacksNow()
        {
            stage.Order(4);
            stage.ClickRow(2, 3);
            stage.Data.SpellPowers[1] = new[]
            {
                ChoiceData.Power(4, 20), ChoiceData.Power(2, 10), ChoiceData.Power(1, 5, SpellLack.Nrg),
            };
            stage.ClickRow(1, 3);
            Assert.That(stage.Choice.IsAiming, Is.False);
            stage.ClickRow(3, 3);
            Assert.That(stage.Choice.IsAiming, Is.True);
        }

        [Test]
        public void ASecondDeviceTakesTheQuestionForARowAway()
        {
            stage.Tam.Member.Worn.Add(new Thing("Bangle"));
            stage.Data.BanglePowers = new[] { ChoiceData.Power(1, 3) };
            stage.Press("4 TAB");
            stage.Begin();
            stage.Press("4 1");
            Assert.That(stage.Choice.IsAiming, Is.True);
            stage.Press("TAB TAB 4");
            Assert.That(stage.Shown, Is.EqualTo("MystechLevelList 430,379 200x24|x1"));
        }

        [Test]
        public void OneWithoutADeviceHasNoList()
        {
            stage.Oda.Gauge = 0f;
            stage.Frame();
            stage.Press("4");
            Assert.That(stage.Asked, Is.EqualTo("for Tam"));
            Assert.That(stage.Shown, Is.Empty);
            stage.Press("1");
            Assert.That(stage.Choice.IsAiming, Is.False);
        }

        [Test]
        public void ARowWithoutPowersIsChosenForGood()
        {
            stage.Data.SpellPowers.Remove(1);
            stage.Order(4);
            stage.ClickRow(2, 3);
            Assert.That(stage.Shown, Is.EqualTo(ROWS.Replace("Mist", "Mist*")));
            stage.ClickRow(1, 3);
            Assert.That(stage.Shown, Is.EqualTo(ROWS.Replace("Spark", "Spark*")));
            stage.Press("TAB");
            stage.Order(4);
            stage.ClickRow(1, 3);
            Assert.That(stage.Shown, Is.EqualTo("MystechLevelList 10,367 200x36|x8|x6"));
        }

        [Test]
        public void AClickThatFailsIsHeardAsASelectionToo()
        {
            FailByClick();
            Assert.That(stage.Heard, Is.EqualTo("select, error, select"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
        }

        [Test]
        public void WithoutAnyPowerItFailsAtTheEndAndTheIconsStay()
        {
            stage.Press("TAB TAB");
            stage.Data.SpellPowers.Clear();
            stage.Press("4 5");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Press("ENTER");
            Assert.That(stage.Heard, Is.EqualTo("select, error"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, let go"));
            Assert.That(stage.News, Is.Empty);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.IsAiming, Is.True);
            stage.Point(440, 450);
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Oda), "only over commands a plaque asks for another");
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_normal 432,363"));
            stage.Press("TAB");
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_norm 432,363"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
        }

        // There is no power any more, though the list still shows some.
        private void FailByClick()
        {
            stage.Press("TAB TAB");
            stage.Data.SpellPowers.Clear();
            stage.Press("4 1");
            stage.Click(18, 370);
        }
    }
}
