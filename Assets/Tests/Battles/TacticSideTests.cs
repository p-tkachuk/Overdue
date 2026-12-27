using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>Who is a friend and who an enemy, also with something on him that turns that round.</summary>
    public sealed class TacticSideTests
    {
        private const int ROWS = 300;

        private static readonly Aim NEAREST = new Aim(AimKind.NearestEnemy);

        private TacticStage stage;
        private Fighter ann, mouse, limb;

        // The Rat is on 1. Beside him are Ann of the party on 2, the Mouse, an enemy, on 3, and Limb, a friend, on 4.
        [SetUp]
        public void SetUp()
        {
            stage = new TacticStage("1: 2 3 4", "2: 1 4", "3: 1 4", "4: 2 3 1", "5");
            stage.AddRat();
            mouse = stage.Add("Mouse", 3, Side.Enemy);
            limb = stage.Add("Limb", 4, Side.Friend);
            ann = stage.Add("Ann", 2);
        }

        [Test]
        public void AFriendIsOnTheSideOfTheParty()
        {
            Assert.That(stage.Find(NEAREST), Is.EqualTo("Ann"));
            Assert.That(stage.Find(NEAREST, limb), Is.EqualTo("Mouse"));
            ann.Member.Health = 0f;
            Assert.That(stage.Find(NEAREST), Is.EqualTo("Limb"));
        }

        [Test]
        public void OneWhoIsASlaveTurnsOnHisOwn()
        {
            TacticStage.Put(stage.Rat, "psyslave");
            Assert.That(stage.Find(NEAREST), Is.EqualTo("Mouse"));
            Assert.That(stage.Find(new Aim(AimKind.EnemyBeside)), Is.EqualTo("Mouse"));
            TacticStage.Put(ann, "psyslave");
            stage.Add("Bob", 5).Spot.Ways.Add(new Way(2, null));
            Assert.That(stage.Find(NEAREST, ann), Is.EqualTo("Limb"));
        }

        [Test]
        public void WhatIsOnOthersDoesNotMatterForAnAim()
        {
            TacticStage.Put(ann, "psyslave");
            TacticStage.Put(ann, "nuts");
            TacticStage.Put(mouse, "psyslave");
            limb.Member.Health = 0f;
            for (int seed = 0; seed < ROWS; seed++)
            {
                Assert.That(stage.Throw(seed).Find(NEAREST), Is.EqualTo("Ann"));
            }
        }

        [Test]
        public void WhatIsOnOthersCountsForANumber()
        {
            AssertCounts(2, 2, 1);
            TacticStage.Put(ann, "psyslave");
            AssertCounts(1, 1, 2);
            TacticStage.Put(mouse, "psyslave");
            AssertCounts(2, 2, 1);
            TacticStage.Put(stage.Rat, "psyslave");
            AssertCounts(1, 1, 2);
        }

        [Test]
        public void OtherEffectsChangeNothing()
        {
            TacticStage.Put(stage.Rat, "poison");
            TacticStage.Put(ann, "winky");
            AssertCounts(2, 2, 1);
            Assert.That(stage.Find(NEAREST), Is.EqualTo("Ann"));
        }

        [Test]
        public void ACoinSaysWhoAreTheEnemiesOfOneWhoIsNuts()
        {
            TacticStage.Put(stage.Rat, "psyslave");
            TacticStage.Put(stage.Rat, "nuts");
            for (int seed = 0; seed < ROWS; seed++)
            {
                Assert.That(
                    stage.Throw(seed).Find(NEAREST), Is.EqualTo(new Dice(seed).Below(2) == 0 ? "Ann" : "Mouse"));
            }
        }

        [Test]
        public void ForWhoIsBesideHimHisCoinIsThrownOnce()
        {
            TacticStage.Put(stage.Rat, "nuts");
            TacticStage.Put(mouse, "psyslave");
            TacticStage.Put(mouse, "nuts");
            TacticStage.Put(limb, "nuts");
            for (int seed = 0; seed < ROWS; seed++)
            {
                var dice = new Dice(seed);
                int enemies = dice.Below(2);
                int expected = (enemies == 0 ? 1 : 0) + (dice.Below(2) == enemies ? 1 : 0)
                    + (dice.Below(2) == enemies ? 1 : 0);
                AssertCount(seed, Topic.EnemiesBeside, expected);
            }
        }

        [Test]
        public void NoCoinIsThrownForTheDead()
        {
            TacticStage.Put(mouse, "nuts");
            TacticStage.Put(limb, "nuts");
            mouse.Member.Health = 0f;
            for (int seed = 0; seed < ROWS; seed++)
            {
                AssertCount(seed, Topic.EnemiesBeside, 1 + (new Dice(seed).Below(2) == 0 ? 1 : 0));
                AssertCount(seed, Topic.Enemies, 1 + (new Dice(seed).Below(2) == 0 ? 1 : 0));
            }
        }

        [Test]
        public void ForACountOfAllHisCoinIsThrownForEach()
        {
            TacticStage.Put(stage.Rat, "nuts");
            TacticStage.Put(limb, "nuts");
            for (int seed = 0; seed < ROWS; seed++)
            {
                // The Rat himself, the Mouse, Limb and Ann; first the coin of the other, then his.
                var dice = new Dice(seed);
                int enemies = (dice.Below(2) == dice.Below(2) ? 1 : 0) + (dice.Below(2) == 1 ? 1 : 0)
                    + (dice.Below(2) == dice.Below(2) ? 1 : 0) + (dice.Below(2) == 0 ? 1 : 0);
                AssertCount(seed, Topic.Enemies, enemies);
                dice = new Dice(seed);
                int friends = (dice.Below(2) == 1 ? 1 : 0) + (dice.Below(2) == dice.Below(2) ? 1 : 0)
                    + (dice.Below(2) == 0 ? 1 : 0);
                AssertCount(seed, Topic.Friends, friends);
            }
        }

        private void AssertCount(int seed, Topic topic, int expected)
        {
            Condition condition = TacticStage.When(topic, Comparison.Equal, expected);
            Assert.That(stage.Throw(seed).Holds(condition), Is.True, $"{topic} with {seed}");
        }

        private void AssertCounts(int beside, int enemies, int friends)
        {
            AssertCount(TacticStage.SEED, Topic.EnemiesBeside, beside);
            AssertCount(TacticStage.SEED, Topic.Enemies, enemies);
            AssertCount(TacticStage.SEED, Topic.Friends, friends);
        }
    }
}
