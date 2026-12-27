using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>Which rule is taken, and when a condition holds.</summary>
    public sealed class TacticRuleTests
    {
        private TacticStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new TacticStage("1: 2 3 9", "2: 1", "3: 1", "4: 1", "5");
            stage.AddRat();
        }

        [Test]
        public void TheFirstRuleThatHoldsIsTaken()
        {
            Assert.That(stage.Choose(
                TacticStage.Rule(TacticStage.Never(), "no"), TacticStage.Rule(TacticStage.Always(), "bite", "run"),
                TacticStage.Rule(TacticStage.Always(), "late")), Is.EqualTo("bite run"));
        }

        [Test]
        public void WhenNoneHoldsNothingIsDone()
        {
            Assert.That(stage.Choose(TacticStage.Rule(TacticStage.Never(), "no")), Is.Empty);
            Assert.That(stage.Choose(), Is.Empty);
        }

        [Test]
        public void ItGoesOnBehindARuleInWhichNoneHolds()
        {
            Rule outer = TacticStage.Outer(
                TacticStage.Always(), TacticStage.Rule(TacticStage.Never(), "no"),
                TacticStage.Outer(TacticStage.Always(), TacticStage.Rule(TacticStage.Never(), "neither")));
            Assert.That(
                stage.Choose(outer, TacticStage.Rule(TacticStage.Always(), "behind")), Is.EqualTo("behind"));
        }

        [Test]
        public void TheFirstInsideARuleIsTaken()
        {
            Rule outer = TacticStage.Outer(
                TacticStage.Always(), TacticStage.Rule(TacticStage.Never(), "no"),
                TacticStage.Rule(TacticStage.Always(), "inside"), TacticStage.Rule(TacticStage.Always(), "late"));
            Assert.That(
                stage.Choose(outer, TacticStage.Rule(TacticStage.Always(), "behind")), Is.EqualTo("inside"));
        }

        [Test]
        public void InsideOneThatDoesNotHoldNothingIsLookedAt()
        {
            Rule outer = TacticStage.Outer(TacticStage.Never(), TacticStage.Rule(TacticStage.Always(), "inside"));
            Assert.That(stage.Choose(outer), Is.Empty);
        }

        [TestCase(true, true, false, "yes")]
        [TestCase(true, false, false, "")]
        [TestCase(false, true, false, "")]
        [TestCase(false, true, true, "yes")]
        [TestCase(true, false, true, "yes")]
        [TestCase(false, false, true, "")]
        public void AllConditionsHaveToHoldOrOne(bool one, bool other, bool isAnyEnough, string expected)
        {
            var conditions = new[]
            {
                one ? TacticStage.Always() : TacticStage.Never(), other ? TacticStage.Always() : TacticStage.Never(),
            };
            Assert.That(stage.Choose(TacticStage.Rule(conditions, isAnyEnough, "yes")), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NoFurtherConditionIsLookedAtThanNeeded(bool isAnyEnough)
        {
            // To count the enemies takes coins, as he is nuts. When none is thrown the draw is the first of the row.
            TacticStage.Put(stage.Rat, "nuts");
            var conditions = new[]
            {
                isAnyEnough ? TacticStage.Always() : TacticStage.Never(),
                TacticStage.When(Topic.Enemies, Comparison.More, 9),
            };
            Rule after = TacticStage.Rule(TacticStage.Always(), "1:a", "1:b");
            for (int seed = 0; seed < 100; seed++)
            {
                var rule = new Rule(conditions, isAnyEnough, new Move[0], new[] { after });
                string drawn = new Dice(seed).Share() < 0.5f ? "a" : "b";
                Assert.That(stage.Throw(seed).Choose(rule, after), Is.EqualTo(drawn));
            }
        }

        [TestCase(Comparison.Less, "4")]
        [TestCase(Comparison.Equal, "5")]
        [TestCase(Comparison.More, "6")]
        [TestCase(Comparison.Unequal, "4 6")]
        public void ANumberIsHeldAgainstAnother(Comparison comparison, string holds)
        {
            Condition condition = TacticStage.When(Topic.Variable, comparison, 5, "@crown");
            string found = string.Empty;
            foreach (int number in new[] { 4, 5, 6 })
            {
                stage.Numbers["@crown"] = number;
                found += stage.Holds(condition) ? number + " " : string.Empty;
            }

            Assert.That(found.TrimEnd(), Is.EqualTo(holds));
        }

        [TestCase(2.9, 2)]
        [TestCase(-1.5, -1)]
        public void AVariableIsCutToAWholeNumber(double number, int expected)
        {
            stage.Numbers["B[$@nest$]"] = number;
            Assert.That(
                stage.Holds(TacticStage.When(Topic.Variable, Comparison.Equal, expected, "B[$@nest$]")), Is.True);
        }

        [Test]
        public void HealthIsCutToo()
        {
            stage.Rat.Member.Health = 99.9f;
            Assert.That(stage.Holds(TacticStage.When(Topic.Health, Comparison.Equal, 99)), Is.True);
            Assert.That(stage.Holds(TacticStage.When(Topic.HealthShare, Comparison.Equal, 49)), Is.True);
        }

        [TestCase(57f, 100f, 57)]
        [TestCase(29f, 100f, 29)]
        [TestCase(300f, 200f, 150)]
        public void TheShareOfHealthIsWorkedOutWithFloats(float health, float most, int expected)
        {
            (stage.Rat.Member.Health, stage.Rat.Member.MostHealth) = (health, most);
            Assert.That(stage.Holds(TacticStage.When(Topic.HealthShare, Comparison.Equal, expected)), Is.True);
        }

        [Test]
        public void EnemiesBesideAreCountedByTheWaysFromHisSpot()
        {
            // There is a way to him from spot 4, but none back.
            stage.Add("Ann", 2);
            stage.Add("Bob", 4);
            Fighter cid = stage.Add("Cid", 3);
            stage.Add("Mouse", 5, Side.Enemy);
            Assert.That(stage.Holds(TacticStage.When(Topic.EnemiesBeside, Comparison.Equal, 2)), Is.True);
            cid.Member.Health = 0f;
            Assert.That(stage.Holds(TacticStage.When(Topic.EnemiesBeside, Comparison.Equal, 1)), Is.True);
            stage.Rat.Spot.Ways.RemoveAt(0);
            Assert.That(stage.Holds(TacticStage.When(Topic.EnemiesBeside, Comparison.Equal, 0)), Is.True);
        }

        [Test]
        public void TheLivingAreCounted()
        {
            stage.Add("Ann", 2);
            stage.Add("Bob", 3, Side.Friend);
            stage.Add("Cid", 4, Side.Party, 0f);
            stage.Add("Mouse", 5, Side.Enemy);
            stage.Add("Mole", 0, Side.Enemy);
            Assert.That(stage.Holds(TacticStage.When(Topic.Enemies, Comparison.Equal, 2)), Is.True);
            Assert.That(stage.Holds(TacticStage.When(Topic.Friends, Comparison.Equal, 1)), Is.True, "but not himself");
        }

        [Test]
        public void WithoutASpotNobodyIsBesideHim()
        {
            stage.Add("Ann", 2);
            stage.Rat.Spot = null;
            Assert.That(stage.Holds(TacticStage.When(Topic.EnemiesBeside, Comparison.Equal, 0)), Is.True);
            Assert.That(stage.Holds(TacticStage.When(Topic.IsSeen, Comparison.Equal, 0)), Is.False);
        }
    }
}
