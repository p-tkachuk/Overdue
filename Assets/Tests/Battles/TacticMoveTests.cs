using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>Which moves of a rule are made.</summary>
    public sealed class TacticMoveTests
    {
        private const int ROWS = 400;

        private TacticStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new TacticStage("1");
            stage.AddRat();
        }

        [Test]
        public void MovesWithoutAShareAreAllMade()
        {
            Assert.That(Choose("a", "b", "c"), Is.EqualTo("a b c"));
        }

        [TestCase("4:a 1:b", 0.8, 1.0)]
        [TestCase("1:a 1:b 1:c", 1 / 3.0, 2 / 3.0, 4 / 3.0)]
        [TestCase("2:a 2:b 1:c 1:d", 1 / 3.0, 2 / 3.0, 7 / 6.0, 7 / 3.0)]
        [TestCase("1:a 8:b 8:c", 1 / 17.0, 9 / 17.0, 18 / 17.0)]
        [TestCase("1:a 10:b", 1 / 11.0, 1.0)]
        public void OneOfThoseWithAShareIsDrawn(string moves, params double[] bounds)
        {
            for (int seed = 0; seed < ROWS; seed++)
            {
                double share = new Dice(seed).Share();
                int place = bounds.TakeWhile(bound => bound <= share).Count();
                string drawn = stage.Throw(seed).Choose(TacticStage.Rule(TacticStage.Always(), moves.Split(' ')));
                Assert.That(drawn, Is.EqualTo("abcd".Substring(place, 1)), $"with {share}");
            }
        }

        [Test]
        public void ItTakesThePlaceOfTheFirstWithAShare()
        {
            string[] found = Enumerable.Range(0, ROWS)
                .Select(seed => stage.Throw(seed).Choose(
                    TacticStage.Rule(TacticStage.Always(), "a", "2:b", "c", "1:d", "e")))
                .Distinct().OrderBy(text => text).ToArray();
            Assert.That(found, Is.EqualTo(new[] { "a b c e", "a d c e" }));
        }

        [Test]
        public void TheOnlyOneWithAShareIsAlwaysMade()
        {
            for (int seed = 0; seed < ROWS; seed++)
            {
                stage.Throw(seed);
                Assert.That(Choose("3:a", "b"), Is.EqualTo("a b"));
            }
        }

        [Test]
        public void ForTheOnlyOneDiceAreThrownToo()
        {
            for (int seed = 0; seed < ROWS; seed++)
            {
                var dice = new Dice(seed);
                dice.Share();
                stage.Throw(seed);
                Choose("3:a");
                Assert.That(Choose("1:a", "1:b"), Is.EqualTo(dice.Share() < 0.5f ? "a" : "b"));
            }
        }

        [Test]
        public void ItIsDrawnWithTheNumberThatIsGivenForItAndNotWithDice()
        {
            stage.Draw(0.49f, 0.5f, 0f, 0.999f);
            Assert.That(
                Enumerable.Range(0, 4).Select(_ => Choose("1:a", "1:b")), Is.EqualTo(new[] { "a", "b", "a", "b" }));
        }

        [Test]
        public void EachChoiceIsDrawnAnew()
        {
            Rule rule = TacticStage.Rule(TacticStage.Always(), "1:a", "1:b");
            var dice = new Dice(TacticStage.SEED);
            string expected = string.Concat(Enumerable.Range(0, 50).Select(_ => dice.Share() < 0.5f ? "a" : "b"));
            Assert.That(string.Concat(Enumerable.Range(0, 50).Select(_ => stage.Choose(rule))), Is.EqualTo(expected));
        }

        private string Choose(params string[] moves) => stage.Choose(TacticStage.Rule(TacticStage.Always(), moves));
    }
}
