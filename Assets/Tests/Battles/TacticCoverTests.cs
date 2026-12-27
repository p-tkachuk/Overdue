using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>Who is seen, and where he hides.</summary>
    public sealed class TacticCoverTests
    {
        private static readonly Condition SEEN = TacticStage.When(Topic.IsSeen, Comparison.Equal, 0);

        private TacticStage stage;
        private Fighter ann, bob;

        // The Rat is on 1, Ann on 5, Bob on 6. The spots 2, 3 and 4 are free, and 7 and 8 behind each other.
        [SetUp]
        public void SetUp()
        {
            stage = new TacticStage("1: 2 7", "2: 3 1", "3: 4", "4", "5", "6", "7: 8", "8", "9");
            stage.AddRat();
            ann = stage.Add("Ann", 5);
            bob = stage.Add("Bob", 6);
        }

        [Test]
        public void OneEnemyWhoSeesHimIsEnough()
        {
            Assert.That(stage.Holds(SEEN), Is.True);
            Block("1-5");
            Assert.That(stage.Holds(SEEN), Is.True);
            Block("1-6");
            Assert.That(stage.Holds(SEEN), Is.False);
        }

        [Test]
        public void TheLineIsDrawnFromHisSpot()
        {
            Block("5-1", "6-1");
            Assert.That(stage.Holds(SEEN), Is.True);
            Assert.That(stage.Field.Passed, Is.Empty);
        }

        [Test]
        public void TheDeadSeeHimToo()
        {
            ann.Member.Health = 0f;
            Block("1-6");
            Assert.That(stage.Holds(SEEN), Is.True);
        }

        [Test]
        public void FriendsDoNotCount()
        {
            stage.Add("Mouse", 2, Side.Enemy);
            Block("1-5", "1-6");
            Assert.That(stage.Holds(SEEN), Is.False);
            TacticStage.Put(stage.Rat, "psyslave");
            Assert.That(stage.Holds(SEEN), Is.True);
        }

        [Test]
        public void WhoIsNutsThrowsOneCoinForAll()
        {
            stage.Add("Mouse", 2, Side.Enemy);
            Block("1-5", "1-6");
            TacticStage.Put(stage.Rat, "nuts");
            for (int seed = 0; seed < 100; seed++)
            {
                Assert.That(stage.Throw(seed).Holds(SEEN), Is.EqualTo(new Dice(seed).Below(2) == 1));
            }
        }

        [Test]
        public void WhoIsNutsHidesFromThoseOfOneCoin()
        {
            // Only the Mouse has no clear line to 3, and only Ann none to 4.
            stage.Add("Mouse", 9, Side.Enemy);
            Block("9-3", "5-4");
            TacticStage.Put(stage.Rat, "nuts");
            for (int seed = 0; seed < 100; seed++)
            {
                stage.Throw(seed);
                Assert.That(Cover(), Is.EqualTo(new Dice(seed).Below(2) == 0 ? 4 : 3));
            }
        }

        [Test]
        public void WhoIsNotSeenStays()
        {
            Block("1-5", "1-6", "5-2", "6-2");
            Assert.That(Cover(), Is.EqualTo(0));
        }

        [Test]
        public void HeGoesWhereOneDoesNotSeeHim()
        {
            Assert.That(Cover(), Is.EqualTo(0), "all see everything");
            Block("6-4");
            Assert.That(Cover(), Is.EqualTo(4));
            Block("5-8");
            Assert.That(Cover(), Is.EqualTo(8), "it is nearer, though it comes later");
            Block("5-2");
            Assert.That(Cover(), Is.EqualTo(2), "it is nearer still");
        }

        [Test]
        public void TheLineIsDrawnFromTheEnemyPastHim()
        {
            Block("2-5", "2-6", "7-5");
            Assert.That(Cover(), Is.EqualTo(0));
            Assert.That(stage.Field.Passed, Has.Member("5-2 past Rat").And.Member("6-7 past Rat"));
        }

        [Test]
        public void OfThoseEquallyNearTheFirstIsTaken()
        {
            Block("5-8", "5-3");
            Assert.That(Cover(), Is.EqualTo(3));
            Block("5-7", "5-2");
            Assert.That(Cover(), Is.EqualTo(2));
        }

        [Test]
        public void ItIsFreeAndCanBeReached()
        {
            Block("5-9");
            Assert.That(Cover(), Is.EqualTo(0), "no way leads there");
            Block("5-2", "5-3");
            Fighter mouse = stage.Add("Mouse", 2, Side.Enemy, 0f);
            Assert.That(Cover(), Is.EqualTo(0), "somebody dead lies in the way");
            mouse.Spot = null;
            Assert.That(Cover(), Is.EqualTo(2));
        }

        [Test]
        public void HisOwnSpotIsNoCover()
        {
            Block("5-1", "6-1");
            Assert.That(Cover(), Is.EqualTo(0));
        }

        [Test]
        public void TheDeadCountForACoverToo()
        {
            bob.Member.Health = 0f;
            Block("6-3");
            Assert.That(Cover(), Is.EqualTo(3));
        }

        [Test]
        public void WithoutASpotHeFindsNone()
        {
            Block("5-2");
            stage.Rat.Spot = null;
            Assert.That(Cover(), Is.EqualTo(0));
        }

        private int Cover() => stage.Tactician.FindCover(stage.Battle, stage.Rat)?.Block.Number ?? 0;

        private void Block(params string[] lines) => stage.Field.Blocked.UnionWith(lines);
    }
}
