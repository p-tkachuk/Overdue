using NUnit.Framework;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>What a click on a target and the key Enter choose, which is not always what it is aimed at.</summary>
    [TestFixture]
    public sealed class ChoiceTurnTests
    {
        private ChoiceStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ChoiceStage();
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(2, 10), ChoiceData.Power(1, 5) };
            stage.Begin();
        }

        [TestCase(1, 0, 18, 370, "Attack Oda Gnaw", "select, select, select")]
        [TestCase(3, 1, 230, 400, "Item Oda Vex Salve", "select, select, select, select")]
        [TestCase(5, 1, 18, 370, "Skill Oda Gnaw Jab", "select, select, select")]
        [TestCase(4, 1, 20, 400, "Mystech Oda Oda row 0 times 2", "select, select, select")]
        public void AClickChooses(int command, int row, int x, int y, string turn, string heard)
        {
            stage.Order(command);
            if (row > 0)
            {
                stage.ClickRow(row, command == 5 ? 3 : 2);
            }

            stage.Click(x, y);
            Assert.That(stage.Asked, Is.EqualTo($"for Oda, {turn}"));
            Assert.That(stage.Heard, Is.EqualTo(heard));
            Assert.That(stage.Viewed, Does.EndWith("let go"));
        }

        [Test]
        public void AClickOnOneWhoIsRefusedDoesNothing()
        {
            stage.Order(1);
            stage.Click(230, 400);
            Assert.That(stage.Asked, Is.EqualTo("for Oda"));
            Assert.That(stage.Heard, Is.EqualTo("select"));
            Assert.That(stage.Choice.Help, Is.Empty);
            Assert.That(stage.Aim, Is.EqualTo("Refused Vex"));
        }

        [Test]
        public void ButHeIsTakenWhenAKeyHasAimedElsewhereMeanwhile()
        {
            stage.Order(1);
            stage.Point(230, 400);
            stage.Press("1");
            stage.Hold(230, 400);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Vex"));
        }

        [TestCase("1 1 ENTER", "Attack Oda Gnaw")]
        [TestCase("1 2 KP_ENTER", "Attack Oda Nib")]
        [TestCase("2 SPACE", "Move Oda 6")]
        [TestCase("3 1 3 ENTER", "Item Oda Tam Salve")]
        [TestCase("4 2 ENTER", "Mystech Oda Gnaw row 0 times 1")]
        [TestCase("5 1 2 ENTER", "Skill Oda Nib Jab")]
        [TestCase("5 2 ENTER", "Skill Oda Oda Mend")]
        [TestCase("3 1 3 TAB 3 2 ENTER", "Item Oda Gnaw Bomb")]
        [TestCase("ENTER 3 ENTER 2 SPACE", "Item Oda Gnaw Bomb")]
        public void EnterChoosesWhoHasTheLastNumber(string keys, string turn)
        {
            stage.Press(keys);
            Assert.That(stage.Asked.Replace("for Oda, for nobody, ", string.Empty), Is.EqualTo($"for Oda, {turn}"));
            Assert.That(stage.Viewed, Does.EndWith("let go"));
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Tam));
        }

        [Test]
        public void AfterAStrikeByKeyThatIsHisOwnNumber()
        {
            stage.Ground.Far.Add("1-4");
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open Nib"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Gnaw"), "Nib is aimed at, but 1 was pressed");
        }

        [Test]
        public void ThePointerAimsButEnterGoesByTheNumber()
        {
            stage.Order(1);
            stage.Point(51, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda"), "no number was pressed yet");
            stage.Press("9 ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda"), "nobody has it");
            stage.Press("1 ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Gnaw"));
        }

        [Test]
        public void EscapeForgetsTheNumberAndTabDoesNot()
        {
            stage.Press("1 1 TAB");
            stage.Order(1);
            stage.Point(51, 370);
            stage.Press("ESCAPE");
            stage.Order(1);
            stage.PointAway();
            stage.Point(51, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Does.Not.Contain("Attack"));
            stage.Press("1 TAB");
            stage.PointAway();
            stage.Order(1);
            stage.Point(51, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Does.EndWith("Attack Oda Gnaw"));
        }

        [Test]
        public void WithoutALastNumberEnterTakesNoStepEither()
        {
            stage.Press("2 ESCAPE");
            stage.Order(2);
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 7"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Does.Not.Contain("Move"));
        }

        [Test]
        public void ANumberIsTheLastAlsoWhenNobodyIsAsked()
        {
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Frame();
            stage.Press("2");
            stage.Oda.Gauge = 1f;
            stage.Order(1);
            stage.Point(18, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Nib"));
        }

        [Test]
        public void ANumberCanChooseADyingOne()
        {
            stage.Order(1);
            stage.Point(51, 370);
            stage.Gnaw.Member.Health = 0f;
            stage.Choice.Press("1");
            stage.Choice.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda"), "the number has aimed at nobody");
            stage.Frame();
            stage.PointAway();
            stage.Point(51, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Gnaw"));
        }

        [Test]
        public void AThingIsTheOneThatHasThePlaceNow()
        {
            stage.Press("3 2");
            stage.Things.RemoveAt(0);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.Heard, Is.EqualTo("select, select, error"));
        }
    }
}
