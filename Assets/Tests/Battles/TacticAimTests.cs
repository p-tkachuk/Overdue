using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>At whom a move is aimed.</summary>
    public sealed class TacticAimTests
    {
        private const int ROWS = 200;

        // Beside spot 1 are 2, 3 and 4. Behind 2 is 5, behind that 6. Nothing leads to 7.
        private static readonly string[] SPOTS = { "1: 2 3 4", "2: 1 5", "3: 1 5", "4: 1", "5: 2 6", "6: 5", "7: 1" };

        private TacticStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new TacticStage(SPOTS);
            stage.AddRat();
        }

        [Test]
        public void AMoveCanBeAimedAtNobodyOrAtHimself()
        {
            Assert.That(stage.Find(default), Is.EqualTo("nobody"));
            Assert.That(stage.Find(new Aim(AimKind.Himself)), Is.EqualTo("Rat"));
        }

        [Test]
        public void TheNearestIsTheOneWithTheShortestWay()
        {
            Add("Ann 7", "Bob 6", "Cid 5");
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy)), Is.EqualTo("Cid"));
        }

        [TestCase("Ann 2 Bob 3", "Bob")]
        [TestCase("Ann 2 Bob 3 Cid 4", "Bob")]
        [TestCase("Ann 5 Bob 3 Cid 4", "Bob")]
        [TestCase("Ann 2 Bob 5 Cid 4", "Cid")]
        [TestCase("Ann 2 Bob 3 Cid 5", "Bob")]
        [TestCase("Ann 7 Bob 6", "Bob")]
        [TestCase("Ann 7 Bob 5 Cid 2", "Cid")]
        public void OfThoseEquallyNearOneIsLaidDown(string party, string expected)
        {
            Add(party.Split(' ').Select((word, at) => (word, at)).GroupBy(pair => pair.at / 2)
                .Select(pair => string.Join(" ", pair.Select(one => one.word))).ToArray());
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy)), Is.EqualTo(expected));
        }

        [Test]
        public void WhoCannotBeReachedIsFarthestButThere()
        {
            Add("Ann 7");
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy)), Is.EqualTo("Ann"));
            Assert.That(stage.Find(new Aim(AimKind.EnemyBeside)), Is.EqualTo("nobody"));
        }

        [Test]
        public void TheDeadAreLeftOutButInTheWay()
        {
            Add("Ann 2", "Bob 5", "Cid 3");
            stage.Add("Dee", 6);
            Health("Ann", 0f);
            Health("Cid", 0f);
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy)), Is.EqualTo("Dee"), "nobody can be reached");
            Assert.That(stage.Find(new Aim(AimKind.EnemyBeside)), Is.EqualTo("nobody"));
        }

        [Test]
        public void WithNobodyThereItIsAimedAtNobody()
        {
            stage.Add("Mouse", 2, Side.Enemy);
            stage.Add("Ann", 0);
            foreach (AimKind kind in new[] { AimKind.NearestEnemy, AimKind.EnemyBeside, AimKind.AnyEnemy })
            {
                Assert.That(stage.Find(new Aim(kind)), Is.EqualTo("nobody"));
                Assert.That(stage.Find(new Aim(kind, AimChoice.MostHealth)), Is.EqualTo("nobody"));
            }
        }

        [Test]
        public void HealthDecidesAmongTheNearest()
        {
            Add("Ann 2", "Bob 3", "Cid 4", "Dee 5");
            Health("Ann", 30f);
            Health("Bob", 40f);
            Health("Cid", 20f);
            Health("Dee", 1f);
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy, AimChoice.LeastHealth)), Is.EqualTo("Cid"));
            Health("Dee", 99f);
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy, AimChoice.MostHealth)), Is.EqualTo("Bob"));
        }

        [Test]
        public void HealthDecidesAmongAll()
        {
            Add("Ann 2", "Bob 7", "Cid 5");
            Health("Ann", 30f);
            Health("Bob", 20f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("Bob"));
            Health("Bob", 60f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.MostHealth)), Is.EqualTo("Bob"));
        }

        // The list is Bob, Cid, Ann, Dee. The fraction counts for the next one, but not for the one who is chosen.
        [TestCase(AimChoice.LeastHealth, 50.5f, 50.1f, 60f, "Bob")]
        [TestCase(AimChoice.LeastHealth, 50.5f, 49.9f, 49.1f, "Cid")]
        [TestCase(AimChoice.MostHealth, 50.5f, 50.9f, 50f, "Cid")]
        [TestCase(AimChoice.MostHealth, 50.9f, 50.5f, 50.1f, "Ann")]
        [TestCase(AimChoice.MostHealth, 50.5f, 50f, 50f, "Bob")]
        public void AmongTheNearestTheFractionCountsForTheNext(
            AimChoice choice, float bob, float cid, float ann, string expected)
        {
            Add("Ann 2", "Bob 3", "Cid 4", "Dee 5");
            Health("Bob", bob);
            Health("Cid", cid);
            Health("Ann", ann);
            Assert.That(stage.Find(new Aim(AimKind.NearestEnemy, choice)), Is.EqualTo(expected));
        }

        [Test]
        public void AmongAllOfThePartyTheFractionCounts()
        {
            // The list is Bob, Ann.
            Add("Ann 2", "Bob 3");
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("Ann"), "in order");
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.MostHealth)), Is.EqualTo("Ann"), "in order");
            Health("Bob", 50.1f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("Ann"));
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.MostHealth)), Is.EqualTo("Bob"));
        }

        [Test]
        public void OfThePartyTheDeadHaveTheLeastHealthAndFriendsDoNotCount()
        {
            Add("Ann 2", "Bob 5");
            stage.Add("Limb", 3, Side.Friend, 1f);
            stage.Add("Mole", 4, Side.Friend, 99f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.MostHealth)), Is.EqualTo("Ann"));
            Health("Bob", 0f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("Bob"));
            Health("Ann", 0f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("Ann"), "in order");
            Health("Limb", 0f);
            Health("Mole", 0f);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("nobody"));
        }

        [Test]
        public void WithFriendsAloneNobodyOfThePartyIsFound()
        {
            stage.Add("Limb", 3, Side.Friend);
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("nobody"));
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy)), Is.EqualTo("Limb"));
        }

        [Test]
        public void OfTheOtherSideTheDeadDoNotCount()
        {
            stage.Add("Mouse", 2, Side.Enemy, 0f);
            stage.Add("Mole", 3, Side.Enemy, 20f);
            stage.Add("Vole", 5, Side.Enemy, 30f);
            TacticStage.Put(stage.Rat, "psyslave");
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.LeastHealth)), Is.EqualTo("Mole"));
            Assert.That(stage.Find(new Aim(AimKind.AnyEnemy, AimChoice.MostHealth)), Is.EqualTo("Vole"));
        }

        [Test]
        public void AnyButTheFarthestCanBeTheOne()
        {
            Add("Ann 5", "Bob 6", "Cid 2");
            string[] list = { "Cid", "Ann" };
            for (int seed = 0; seed < ROWS; seed++)
            {
                Assert.That(
                    stage.Throw(seed).Find(new Aim(AimKind.AnyEnemy)), Is.EqualTo(list[new Dice(seed).Below(2)]));
            }
        }

        [Test]
        public void TheOnlyOneIsTakenWithoutDice()
        {
            Add("Ann 5");
            for (int seed = 0; seed < ROWS; seed++)
            {
                Assert.That(stage.Throw(seed).Find(new Aim(AimKind.AnyEnemy)), Is.EqualTo("Ann"));
                AssertNothingWasThrown(seed);
            }
        }

        [TestCase("2 3 4", "Bob Cid Ann")]
        [TestCase("2 3 4 5", "Bob Cid Ann")]
        [TestCase("2 3 5 6", "Bob Ann")]
        [TestCase("5 6 3", "Cid")]
        public void OneBesideHimIsFoundByGoingRound(string places, string beside)
        {
            string[] names = { "Ann", "Bob", "Cid", "Dee" };
            string[] spots = places.Split(' ');
            Add(spots.Select((spot, at) => names[at] + " " + spot).ToArray());
            string[] ring = Ring(beside, spots.Length);
            for (int seed = 0; seed < ROWS; seed++)
            {
                int place = 2 * new Dice(seed).Below(spots.Length) % ring.Length;
                Assert.That(stage.Throw(seed).Find(new Aim(AimKind.EnemyBeside)), Is.EqualTo(ring[place]));
            }
        }

        [Test]
        public void WithNobodyBesideHimNoDiceAreThrown()
        {
            Add("Ann 5", "Bob 6");
            for (int seed = 0; seed < ROWS; seed++)
            {
                Assert.That(stage.Throw(seed).Find(new Aim(AimKind.EnemyBeside)), Is.EqualTo("nobody"));
                AssertNothingWasThrown(seed);
            }
        }

        [TestCase("5", "5")]
        [TestCase("2", "Ann")]
        [TestCase("101", "Ann")]
        [TestCase("100", "Rat")]
        [TestCase("88", "nobody")]
        [TestCase("@nest", "6")]
        [TestCase("@none", "nobody")]
        public void ASpotIsFoundByItsNumberOrByWhoeverIsThere(string value, string expected)
        {
            Add("Ann 2");
            stage.Numbers["@nest"] = 6.7;
            Assert.That(stage.Find(new Aim(AimKind.Block, AimChoice.Any, "uid", value)), Is.EqualTo(expected));
            Assert.That(stage.Find(new Aim(AimKind.Block, AimChoice.Any, "UID", value)), Is.EqualTo(expected));
        }

        [Test]
        public void ASpotComesBeforeSomebodyWithItsNumber()
        {
            // The Rat has the number 100, as the first who comes.
            stage = new TacticStage("1: 100", "100");
            stage.AddRat();
            Assert.That(stage.Find(new Aim(AimKind.Block, AimChoice.Any, "uid", "100")), Is.EqualTo("100"));
        }

        [Test]
        public void SomebodyIsFoundByAWordOfHisBlock()
        {
            Add("Ann 2");
            stage.Add("Mouse", 5, Side.Enemy, 0f, "targetname", "monster2");
            stage.Add("Mole", 6, Side.Enemy, 50f, "targetname", "monster2", "message", "monster3");
            Assert.That(ByWord("targetname", "monster2"), Is.EqualTo("Mouse"), "the first, though he is dead");
            Assert.That(ByWord("TargetName", "monster2"), Is.EqualTo("Mouse"));
            Assert.That(ByWord("targetname", "Monster2"), Is.EqualTo("nobody"));
            Assert.That(ByWord("message", "monster3"), Is.EqualTo("Mole"));
            Assert.That(ByWord("targetname", "monster3"), Is.EqualTo("nobody"));
        }

        [Test]
        public void WhoHasNoSpotIsPassedOver()
        {
            stage.Add("Mouse", 0, Side.Enemy, 50f, "targetname", "monster2");
            stage.Add("Mole", 6, Side.Enemy, 50f, "targetname", "monster2");
            Assert.That(ByWord("targetname", "monster2"), Is.EqualTo("Mole"));
        }

        [Test]
        public void WithoutASpotNobodyIsAimedAt()
        {
            Add("Ann 2");
            stage.Rat.Spot = null;
            foreach (AimKind kind in new[] { AimKind.Himself, AimKind.NearestEnemy, AimKind.AnyEnemy })
            {
                Assert.That(stage.Find(new Aim(kind)), Is.EqualTo("nobody"));
            }
        }

        private static string[] Ring(string beside, int count) => beside.Split(' ').Take(count).ToArray();

        private string ByWord(string key, string value) =>
            stage.Find(new Aim(AimKind.Block, AimChoice.Any, key, value));

        private void Add(params string[] party)
        {
            foreach (string[] one in party.Select(text => text.Split(' ')))
            {
                stage.Add(one[0], int.Parse(one[1]));
            }
        }

        private void Health(string name, float health) =>
            stage.Battle.Fighters.First(one => one.Member.Name == name).Member.Health = health;

        // The next that is drawn is the first of the row.
        private void AssertNothingWasThrown(int seed)
        {
            string expected = new Dice(seed).Share() < 0.5f ? "a" : "b";
            string drawn = stage.Choose(TacticStage.Rule(TacticStage.Always(), "1:a", "1:b"));
            Assert.That(drawn, Is.EqualTo(expected));
        }
    }
}
