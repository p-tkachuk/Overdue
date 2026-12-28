using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    [TestFixture]
    public sealed class PlaqueGaugeTests
    {
        private const int FROM = 6;
        private const int LAST = 53;
        private const int MIDDLE = 30;
        private const string RED = "FF0000";
        private PlaqueStage stage;

        [SetUp]
        public void SetUp() => stage = new PlaqueStage();

        // In the first after 0 the angle is 36.8 degrees, and 17.96 are cut to 17.
        [TestCase(0f, "nowhere")]
        [TestCase(-0.5f, "nowhere")]
        [TestCase(0.1022f, "46,6")]
        [TestCase(0.125f, "53,6")]
        [TestCase(0.1478f, "53,11")]
        [TestCase(0.25f, "53,29")]
        [TestCase(0.3522f, "53,46")]
        [TestCase(0.3978f, "47,53")]
        [TestCase(0.6022f, "12,53")]
        [TestCase(0.6478f, "6,47")]
        [TestCase(0.75f, "6,30")]
        [TestCase(0.8522f, "6,12")]
        [TestCase(0.8978f, "11,6")]
        [TestCase(0.99f, "27,6")]
        public void ItFillsLikeAClock(float gauge, string expected)
        {
            stage.Oda.Gauge = gauge;
            stage.Paint();
            (int X, int Y)[] rim = Rim().ToArray();
            int red = rim.TakeWhile(at => stage.Under(at.X, at.Y) == RED).Count();

            Assert.That(red == 0 ? "nowhere" : $"{rim[red - 1].X},{rim[red - 1].Y}", Is.EqualTo(expected));
            Assert.That(rim.Skip(red).Any(at => stage.Under(at.X, at.Y) == RED), Is.False);
        }

        [Test]
        public void ItIsFilledFromTheMiddleOn()
        {
            stage.Oda.Gauge = 0.3f;
            stage.Paint();

            Assert.That(stage.Under(31, 28), Is.EqualTo(RED));
            Assert.That(stage.Under(40, 20), Is.EqualTo(RED));
            Assert.That(stage.Under(40, 32), Is.EqualTo(RED));
            Assert.That(stage.Under(40, 38), Is.EqualTo("000000"));
            Assert.That(stage.Under(28, 20), Is.EqualTo("000000"));
            Assert.That(stage.Under(54, 20), Is.EqualTo("000000"));
            Assert.That(stage.Under(40, 5), Is.EqualTo("000000"));
        }

        [TestCase(1f)]
        [TestCase(1.2f)]
        public void FullItIsAGreenSquare(float gauge)
        {
            stage.Oda.Gauge = gauge;
            stage.Paint();

            Assert.That(Rim().All(at => stage.Under(at.X, at.Y) == "00FF00"), Is.True);
            Assert.That(stage.Under(29, 31), Is.EqualTo("00FF00"));
            Assert.That(stage.Under(54, 53), Is.EqualTo("000000"));
            Assert.That(stage.Under(5, 6), Is.EqualTo("000000"));
        }

        [Test]
        public void EachHasHisOwnOnBlackGround()
        {
            stage.Vex.Gauge = 1f;
            stage.Paint();

            Assert.That(stage.Under(20, 20), Is.EqualTo("000000"));
            Assert.That(stage.Under(210 + 20, 20), Is.EqualTo("00FF00"));
            Assert.That(stage.Under(420 + 20, 20), Is.EqualTo("000000"));
            Assert.That(stage.Under(0, 0), Is.EqualTo("000000"));
            Assert.That(stage.Under(199, 99), Is.EqualTo("000000"));
            Assert.That(stage.Under(200, 50), Is.EqualTo("none"));
            Assert.That(stage.Under(50, 100), Is.EqualTo("none"));
            Assert.That(stage.Under(-1, 50), Is.EqualTo("none"));
        }

        // The outermost pixels of the square, clockwise from the one right of its upper middle.
        private static IEnumerable<(int X, int Y)> Rim() =>
            Enumerable.Range(MIDDLE, LAST - MIDDLE).Select(x => (x, FROM))
                .Concat(Enumerable.Range(FROM, LAST - FROM).Select(y => (LAST, y)))
                .Concat(Enumerable.Range(FROM + 1, LAST - FROM).Reverse().Select(x => (x, LAST)))
                .Concat(Enumerable.Range(FROM + 1, LAST - FROM).Reverse().Select(y => (FROM, y)))
                .Concat(Enumerable.Range(FROM, MIDDLE - FROM).Select(x => (x, FROM)));
    }
}
