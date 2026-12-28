using NUnit.Framework;

namespace Overdue.Tests
{
    [TestFixture]
    public sealed class PlaqueHealthTests
    {
        private PlaqueStage stage;

        [SetUp]
        public void SetUp() => stage = new PlaqueStage();

        [Test]
        public void ShieldsTakeTheEndOfTheBar()
        {
            stage.Oda.Member.Shields = 2;

            Assert.That(Bar(), Is.EqualTo("103-156 green, 177 edge, 178-194 grey"));
        }

        [Test]
        public void HealthBeyondTheShieldsIsDarker()
        {
            Have(90f);
            stage.Oda.Member.Shields = 2;

            Assert.That(Bar(), Is.EqualTo("103-175 green, 176-185 over, 186-194 grey"));
        }

        [Test]
        public void HealthThatFillsWhatIsOpenHasItsEdge()
        {
            Have(80f);
            stage.Oda.Member.Shields = 2;

            Assert.That(Bar(), Is.EqualTo("103-175 green, 177 edge, 178-194 grey"));
        }

        [Test]
        public void WithoutShieldsTheEdgeIsBehindTheBar() => Assert.That(Bar(), Is.EqualTo("103-156 yellow, 196 edge"));

        [TestCase(75f, 0, "green")]
        [TestCase(74.9f, 0, "yellow")]
        [TestCase(25f, 0, "yellow")]
        [TestCase(24.9f, 0, "red")]
        [TestCase(20f, 2, "yellow")]
        [TestCase(19.9f, 2, "red")]
        public void ItsColourGoesByWhatIsOpen(float health, int shields, string color)
        {
            Have(health);
            stage.Oda.Member.Shields = shields;

            Assert.That(Bar().Split(',')[0], Does.EndWith(" " + color));
        }

        [TestCase(0.5f, "101-102 red, 196 edge")]
        [TestCase(1.5f, "102 red, 196 edge")]
        [TestCase(2.5f, "196 edge")]
        [TestCase(3.5f, "103 red, 196 edge")]
        [TestCase(0f, "")]
        public void LittleHealthIsALine(float health, string expected)
        {
            Have(health);

            Assert.That(Bar(), Is.EqualTo(expected));
        }

        [Test]
        public void WhatIsLostIsLinedInBlack()
        {
            stage.Oda.ToldHealth = 30f;
            stage.Oda.Member.Shields = 2;

            Assert.That(Bar(), Is.EqualTo("103-129 green, 130-156 green lined 000000, 177 edge, 178-194 grey"));
        }

        [Test]
        public void WhatComesIsLinedInGreenWhateverTheBarHas()
        {
            stage.Oda.ToldHealth = 80f;

            Assert.That(Bar(), Is.EqualTo("103-156 yellow, 158-176 ground lined 003000 00A000, 196 edge"));
        }

        [Test]
        public void ItRunsByThreeTenthsOfTheMostInASecond()
        {
            stage.Oda.Member.MostHealth = 200f;
            stage.Oda.ToldHealth = 30f;
            stage.Frame(0.1f);
            Assert.That(Number(), Is.EqualTo("54"));

            stage.Oda.ToldHealth = 100f;
            stage.Frame(0.05f);
            Assert.That(Number(), Is.EqualTo("57"));
        }

        [Test]
        public void ItDoesNotRunPastWhatWasTold()
        {
            stage.Oda.ToldHealth = 58f;
            stage.Frame(0.1f);
            Assert.That(Number(), Is.EqualTo("58"));

            stage.Oda.ToldHealth = 59f;
            stage.Frame(0.1f);
            Assert.That(Number(), Is.EqualTo("59"));
        }

        [Test]
        public void ItRunsToWhatWasToldAndNotToWhatHeHas()
        {
            stage.Oda.Member.Health = 10f;
            stage.Frame(0.1f);
            Assert.That(Number(), Is.EqualTo("60"));

            stage.Battle.TellBars();
            stage.Frame(0.1f);
            Assert.That(Number(), Is.EqualTo("57"));
        }

        [Test]
        public void ItStandsStillWithTheGamesTime()
        {
            stage.Oda.ToldHealth = 30f;
            stage.Frame(0.1f, isStill: true);

            Assert.That(Number(), Is.EqualTo("60"));
        }

        [Test]
        public void AtTheBeginningItIsThereAtOnceAndTold()
        {
            stage.Oda.Member.Health = 30f;
            stage.Oda.ToldHealth = 90f;
            stage.Vex.ToldHealth = 90f;
            stage.Begin();

            Assert.That(stage.Oda.ToldHealth, Is.EqualTo(30f));
            Assert.That(stage.Vex.ToldHealth, Is.EqualTo(60f));
            stage.Settle();
            Assert.That(Number(), Is.EqualTo("30"));
        }

        [TestCase(65f, "135,404 030303 65")]
        [TestCase(64.9f, "182,404 FFFF00 65")]
        [TestCase(100f, "149,404 030303 100")]
        [TestCase(80f, "142,404 030303 80")]
        [TestCase(20f, "161,404 FF0000 20")]
        [TestCase(6.5f, "159,404 FF0000 7")]
        [TestCase(7.4f, "159,404 FF0000 7")]
        public void ItsNumberStandsInTheWiderPart(float health, string expected)
        {
            Have(health);

            Assert.That(stage.Paint("prochars2").Split(';')[0], Is.EqualTo("prochars2 " + expected));
        }

        [Test]
        public void ItsNumberIsBrightByTheColourOfTheBar()
        {
            Have(60f);
            stage.Oda.Member.Shields = 2;

            Assert.That(stage.Paint("prochars2").Split(';')[0], Does.Contain(" 00FF00 60"));
        }

        [Test]
        public void SomebodyDeadHasAnEmptyBarWithoutANumber()
        {
            stage = new PlaqueStage(1);
            Have(0f);

            Assert.That(Bar(), Is.Empty);
            Assert.That(stage.Paint("prochars2"), Is.Empty);
        }

        [Test]
        public void EachHasHisOwn()
        {
            stage.Vex.ToldHealth = 30f;
            stage.Tam.Member.Shields = 2;
            stage.Frame(0.1f);

            Assert.That(stage.Bar(PlaqueStage.HEALTH, 1), Is.EqualTo(
                "103-129 yellow, 130-153 yellow lined 000000, 196 edge"));
            Assert.That(stage.Bar(PlaqueStage.HEALTH, 2), Is.EqualTo("103-156 green, 177 edge, 178-194 grey"));
        }

        [Test]
        public void WithoutTheFontOnlyTheNumberIsMissing()
        {
            stage.Painter.Missing.Add("prochars2");

            Assert.That(stage.Paint("prochars2"), Is.Empty);
            Assert.That(Bar(), Does.StartWith("103-156 yellow"));
        }

        private string Bar() => stage.Bar(PlaqueStage.HEALTH);

        // At once, as at the beginning of a battle.
        private void Have(float health)
        {
            stage.Oda.Member.Health = health;
            stage.Begin();
            stage.Settle();
        }

        private string Number()
        {
            string[] words = stage.Paint("prochars2").Split(';')[0].Split(' ');
            return words[words.Length - 1];
        }
    }
}
