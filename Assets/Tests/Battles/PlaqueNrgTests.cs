using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    [TestFixture]
    public sealed class PlaqueNrgTests
    {
        private PlaqueStage stage;

        [SetUp]
        public void SetUp() => stage = new PlaqueStage();

        [TestCase(60f, "103-156 green")]
        [TestCase(20f, "103-118 green")]
        [TestCase(0.5f, "101-102 green")]
        [TestCase(0f, "")]
        public void ItIsAlwaysGreen(float nrg, string expected)
        {
            stage.Oda.Member.Nrg = nrg;
            stage.Begin();
            stage.Settle();

            Assert.That(Bar(), Is.EqualTo(expected));
        }

        // As a share that is a float, times 94 without rounding.
        [TestCase(24f, "103-123 green")]
        [TestCase(25f, "103-124 green")]
        [TestCase(47f, "103-147 green")]
        public void ABorderFallsAsItAlwaysDid(float nrg, string expected)
        {
            stage.Oda.Member.MostNrg = 94f;
            stage.Oda.Member.Nrg = nrg;
            stage.Begin();
            stage.Settle();

            Assert.That(Bar(), Is.EqualTo(expected));
        }

        [Test]
        public void WhoCanHaveNoneHasAnEmptyBar()
        {
            stage.Oda.Member.Nrg = stage.Oda.Member.MostNrg = 0f;
            stage.Begin();
            Ask(5, 20);
            stage.Settle();

            Assert.That(Bar(), Is.Empty);
        }

        [Test]
        public void ItRunsToWhatWasToldByThreeTenthsOfTheMostInASecond()
        {
            stage.Oda.Member.MostNrg = 200f;
            stage.Oda.Member.Nrg = 0f;
            stage.Frame(0.1f);
            Assert.That(Bar(), Is.EqualTo("103-128 green"));

            stage.Oda.ToldNrg = 30f;
            stage.Frame(0.1f);
            Assert.That(Bar(), Is.EqualTo("103-125 green"));

            stage.Oda.ToldNrg = 80f;
            stage.Frame(0.05f);
            Assert.That(Bar(), Is.EqualTo("103-126 green"));
        }

        [Test]
        public void TheCostIsRedInAFrameOfTheHighestCost()
        {
            Ask(20, 40);

            Assert.That(Bar(), Is.EqualTo(
                "103-119 green, 120 white, 121-138 green framed, 139-156 red framed, 157 white"));
        }

        [Test]
        public void TheCostsAreNeverMoreThanWhatIsThere()
        {
            Ask(80, 300);

            Assert.That(Bar(), Is.EqualTo("102 white, 103-156 red framed, 157 white"));
        }

        [Test]
        public void ACostOfNothingMarksNothing()
        {
            Ask(0, 40);

            Assert.That(Bar(), Is.EqualTo("103-156 green"));
        }

        [Test]
        public void OnlyWhoIsAskedHasTheCosts()
        {
            Ask(20, 40);

            Assert.That(stage.Bar(PlaqueStage.NRG, 1), Is.EqualTo("103-156 green"));
            stage.Choice.Who = stage.Vex;
            Assert.That(Bar(), Is.EqualTo("103-156 green"));
            Assert.That(stage.Bar(PlaqueStage.NRG, 1), Does.Contain("red framed"));
            stage.Choice.Who = null;
            Assert.That(stage.Bar(PlaqueStage.NRG, 1), Is.EqualTo("103-156 green"));
        }

        [Test]
        public void ItsCostsAreNotThoseOfBouge()
        {
            stage.Choice.Who = stage.Oda;
            stage.Choice.Cost = new ChoiceCost(20, 0, 0);

            Assert.That(Bar(), Is.EqualTo("103-156 green"));
        }

        private string Bar() => stage.Bar(PlaqueStage.NRG);

        private void Ask(int nrg, int most)
        {
            stage.Choice.Who = stage.Oda;
            stage.Choice.Cost = new ChoiceCost(0, nrg, most);
        }
    }
}
