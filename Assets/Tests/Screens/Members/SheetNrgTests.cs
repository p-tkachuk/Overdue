using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The bar with NRG, and what lies over it.</summary>
    [TestFixture]
    public sealed class SheetNrgTests
    {
        private SheetStage stage;
        private Member ada;

        [SetUp]
        public void SetUp()
        {
            stage = new SheetStage();
            ada = SheetStage.FullAda();
        }

        [TestCase(30.9f, true)]
        [TestCase(31f, false)]
        public void ItIsRedWhenItDoesNotPayForTheShields(float nrg, bool isShort)
        {
            (ada.Nrg, ada.Shields, ada.NrgAtOnce) = (nrg, 31, 0);

            stage.Show(ada);

            string color = isShort ? SheetStage.RED : SheetStage.GREEN;
            Assert.That(stage.Row("Nrg"), Does.StartWith($"{(int)nrg} of 80 mark {(int)nrg} {color}, "));
            Assert.That(stage.Shields, Does.Contain(isShort ? SheetStage.RED : SheetStage.DARK_GREEN));
        }

        [Test]
        public void ShieldsThatAreNotPaidForHaveOnlyTheirMark()
        {
            (ada.Nrg, ada.Shields) = (29f, 30);

            stage.Show(ada);

            Assert.That(stage.OverNrg, Is.EqualTo(new[]
            {
                $"bar 455,204: 29 of 80 from 9 {SheetStage.RED}, no frame, lines",
                "bar 455,204: none of 80 mark 60, no frame",
            }));
        }

        [TestCase(20f, 20, "20 of 80 from 0")]
        [TestCase(20f, 45, "20 of 80 from 0")]
        [TestCase(20f, 1, "20 of 80 from 19")]
        public void TheHeldPart(float nrg, int atOnce, string bar)
        {
            (ada.Nrg, ada.NrgAtOnce, ada.Shields) = (nrg, atOnce, 0);

            stage.Show(ada);

            Assert.That(stage.OverNrg[0], Is.EqualTo($"bar 455,204: {bar} {SheetStage.GREEN}, no frame, lines"));
        }

        [TestCase(0, 1.0)]
        [TestCase(20, 0.0)]
        public void WhenNothingIsHeld(int atOnce, double magic)
        {
            ada.NrgAtOnce = atOnce;
            stage.Story.Variables.Set(SheetStage.MAGIC, magic);

            stage.Show(ada);

            Assert.That(
                stage.OverNrg,
                Is.EqualTo(new[] { $"bar 455,204: 30 of 80 mark 60 {SheetStage.DARK_GREEN}, no frame" }));
        }

        [Test]
        public void ACellWithoutShields()
        {
            (ada.Shields, ada.MostShields, ada.NrgAtOnce) = (0, 0, 0);

            stage.Show(ada);

            Assert.That(stage.OverNrg, Is.Empty);
            Assert.That(stage.Row("Nrg"), Does.Contain(SheetStage.GREEN));
        }
    }
}
