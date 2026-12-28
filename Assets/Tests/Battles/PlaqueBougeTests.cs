using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Jab costs 10, Mend 30, Storm 45 and Blast 100 of 100 bouge.</summary>
    [TestFixture]
    public sealed class PlaqueBougeTests
    {
        private const string CROSSED = "graphics/interface/battle/icon_bouge_not.bmp";
        private const string OF_FORTY =
            "103-109 bright, 110 tick, 111-128 bright, 129 tick, 130-137 blue, 143 dim tick";
        private PlaqueStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new PlaqueStage();
            Learn("Jab", "Mend", "Storm");
        }

        [Test]
        public void ItIsBrightAsFarAsTheDearestSkillThatHeCanPay()
        {
            Have(40f);

            Assert.That(Bar(), Is.EqualTo(OF_FORTY));
        }

        [Test]
        public void WhatHeCanPayGoesByWhatIsShownWithoutItsFraction()
        {
            Have(29.9f);
            Assert.That(Bar(), Is.EqualTo("103-109 bright, 110 tick, 111-128 blue, 129 dim tick, 143 dim tick"));

            Have(30f);
            Assert.That(Bar(), Does.StartWith("103-109 bright, 110 tick, 111-128 bright, 129 tick"));
        }

        [Test]
        public void TheOrderOfHisSkillsDoesNotMatter()
        {
            Learn("Storm", "Mend", "Jab");
            Have(40f);

            Assert.That(Bar(), Is.EqualTo(OF_FORTY));
        }

        [Test]
        public void ASkillForAllOfItHasNoTick()
        {
            Learn("Blast");
            Have(40f);
            Assert.That(Bar(), Is.EqualTo("103-137 blue"));

            Have(100f);
            Assert.That(Bar(), Is.EqualTo("103-194 bright"));
        }

        [Test]
        public void WhatIsShownComesFromTheChoice()
        {
            Have(40f);
            stage.Oda.Member.Bouge = 80f;
            stage.Frame(0.1f);

            Assert.That(Bar(), Does.Contain("130-137 blue, 143 dim tick"));
        }

        [Test]
        public void WhatIsPaidIsLinedInBlack()
        {
            Have(40f);
            stage.Oda.Member.Bouge = 20f;

            Assert.That(Bar(), Is.EqualTo(
                "103-109 bright, 110 tick, 111-119 bright, 120-128 bright lined 000000, 129 tick, "
                + "130-137 blue lined 000000, 143 dim tick"));
        }

        [Test]
        public void ASkillWithoutARecordCostsNothing()
        {
            Learn("Lost");
            Have(40f);

            Assert.That(Bar(), Is.EqualTo("103-137 blue"));
            Assert.That(stage.Paint(CROSSED), Does.StartWith($"{CROSSED} 92,438; "));
        }

        [Test]
        public void WithoutASkillItIsEmpty()
        {
            Learn();
            Have(40f);

            Assert.That(Bar(), Is.Empty);
        }

        [Test]
        public void ASkillLearnedMeanwhileCountsFromTheNextBeginningOn()
        {
            Learn("Blast");
            Have(40f);
            stage.Oda.Member.Skills.Add("Jab");
            Assert.That(Bar(), Is.EqualTo("103-137 blue"));

            stage.Begin();
            stage.Settle();
            Assert.That(Bar(), Does.Contain("110 tick"));
        }

        [Test]
        public void TheCostIsRedInAFrameAtTheEndOfWhatIsShown()
        {
            Have(40f);
            Ask(30);

            Assert.That(Bar(), Is.EqualTo(
                "103-109 bright, 110 white, 111-128 red framed, 129 tick framed, 130-137 red framed, 138 white, "
                + "143 dim tick"));
        }

        [Test]
        public void ACostOfAllThatIsShownKeepsItsFrameInTheBar()
        {
            Have(30f);
            Ask(30);

            Assert.That(Bar(), Is.EqualTo(
                "101 red, 102 white, 103-109 red framed, 110 tick framed, 111-128 red framed, 129 white, "
                + "143 dim tick"));
        }

        [Test]
        public void ACostBeyondWhatIsShownReachesOutOfTheBar()
        {
            Have(20f);
            Ask(45);

            Assert.That(Bar(), Is.EqualTo(
                "77 white, 78-109 red framed, 110 tick framed, 111-118 red framed, 119 white, 129 dim tick, "
                + "143 dim tick"));
        }

        [Test]
        public void OnlyWhoIsAskedHasTheCost()
        {
            Have(40f);
            Ask(30);
            stage.Choice.Who = stage.Vex;
            Assert.That(Bar(), Does.Not.Contain("framed"));

            stage.Choice.Who = stage.Oda;
            stage.Choice.Cost = new ChoiceCost(0, 30, 30);
            Assert.That(Bar(), Does.Not.Contain("framed"));
        }

        [Test]
        public void WhoCanPayNoSkillHasACrossedPicture()
        {
            Have(9.9f);
            Assert.That(stage.Paint(CROSSED), Is.EqualTo($"{CROSSED} 92,438; {CROSSED} 302,438; {CROSSED} 512,438"));

            Have(10f);
            Assert.That(stage.Paint(CROSSED), Is.EqualTo($"{CROSSED} 302,438; {CROSSED} 512,438"));
        }

        private string Bar() => stage.Bar(PlaqueStage.BOUGE);

        private void Learn(params string[] skills)
        {
            stage.Oda.Member.Skills.Clear();
            foreach (string skill in skills)
            {
                stage.Oda.Member.Skills.Add(skill);
            }

            stage.Begin();
            stage.Settle();
        }

        private void Have(float bouge) => stage.Choice.Bouge[0] = stage.Oda.Member.Bouge = bouge;

        private void Ask(int cost)
        {
            stage.Choice.Who = stage.Oda;
            stage.Choice.Cost = new ChoiceCost(cost, 0, 0);
        }
    }
}
