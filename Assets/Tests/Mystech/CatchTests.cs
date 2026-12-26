using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What is caught, and how often.</summary>
    public sealed class CatchTests : MystechTestBase
    {
        private const int TIMES = 6000;

        // Beyond this from what is expected comes about one share in a million of so many times.
        private const double SLACK = 0.033;

        private static readonly Nodes[] PAIRS =
        {
            Nodes.White | Nodes.Red, Nodes.White | Nodes.Yellow, Nodes.White | Nodes.Green, Nodes.White | Nodes.Cyan,
            Nodes.White | Nodes.Blue, Nodes.White | Nodes.Purple,
        };

        [Test]
        public void WithoutASpreadABugHasTheNodesAsked()
        {
            Assert.That(
                Shares(() => Caught(MadeUpBugs.MOSS, 4, 0f)?.Count),
                Is.EqualTo(new Dictionary<int, double> { [4] = 1 }));
        }

        [Test]
        public void ASpreadOfOneMakesABugLargerOrSmallerInASeventhOfTheTimesEach()
        {
            Dictionary<int, double> shares = Shares(() => Caught(MadeUpBugs.MOSS, 2, 1f)?.Count);
            Assert.That(shares.Keys, Is.EquivalentTo(new[] { 1, 2, 3 }));
            Assert.That(shares[1], Is.EqualTo(1.0 / 7).Within(SLACK));
            Assert.That(shares[3], Is.EqualTo(1.0 / 7).Within(SLACK));
        }

        [Test]
        public void WithALargeSpreadASmallBugCanGetAway()
        {
            // The spread is up to 2.8 either way: 0.8 of 5.6 leads to no node, 1 of 5.6 to one, and so on.
            Dictionary<int, double> shares = Shares(() => Caught(MadeUpBugs.MOSS, 2, 2f)?.Count);
            Assert.That(shares.Keys, Is.EquivalentTo(new[] { 0, 1, 2, 3, 4 }));
            Assert.That(shares[0], Is.EqualTo(0.8 / 5.6).Within(SLACK));
            Assert.That(shares[1], Is.EqualTo(1 / 5.6).Within(SLACK));
            Assert.That(shares[2], Is.EqualTo(2 / 5.6).Within(SLACK));
            Assert.That(shares[4], Is.EqualTo(0.8 / 5.6).Within(SLACK));
        }

        [Test]
        public void EachOuterNodeIsAsLikely()
        {
            Dictionary<Nodes, double> shares = Shares(() => Caught(MadeUpBugs.MOSS, 2, 0f)?.Nodes);
            Assert.That(shares.Keys, Is.EquivalentTo(PAIRS));
            Assert.That(shares.Values, Is.All.EqualTo(1.0 / 6).Within(SLACK));
        }

        [Test]
        public void ANodeThatIsDrawnTwiceMakesNeighboursLikelier()
        {
            // Two of six are neighbours of the first, and when the first comes again it is one of them too.
            Dictionary<bool, double> shares = Shares(() =>
            {
                int nodes = (int)Caught(MadeUpBugs.MOSS, 3, 0f).Value.Nodes >> 1;
                return (bool?)((nodes & (nodes << 1)) != 0 || (nodes & 1) != 0 && (nodes & 32) != 0);
            });
            Assert.That(shares[true], Is.EqualTo(0.5).Within(SLACK));
        }

        [Test]
        public void ABugThatTheBoxHasIsNotCaughtAgain()
        {
            // The box has all but one, so 20 draws find that one in 97 of 100 times.
            Dictionary<int, double> shares = Shares(() =>
            {
                Story = new Story();
                PAIRS.Skip(1).ToList().ForEach(one => Have(MadeUpBugs.MOSS, one));
                Assert.That(Bugs.Catch(Story, MadeUpBugs.MOSS, 2, 0f), Is.True);
                Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS), Has.Count.EqualTo(6));
                return NodesOf(MadeUpBugs.MOSS).Distinct().Count() < 6 ? 0
                    : NodesOf(MadeUpBugs.MOSS).Contains(RED) ? 2 : (int?)3;
            }, 3000);
            Assert.That(shares.ContainsKey(0), Is.False);
            Assert.That(shares[2], Is.EqualTo(0.974).Within(0.016));
        }

        [Test]
        public void WhenTheBoxHasEachOfThatSizeABugIsLarger()
        {
            PAIRS.ToList().ForEach(one => Have(MadeUpBugs.MOSS, one));
            Assert.That(Bugs.Catch(Story, MadeUpBugs.MOSS, 2, 0f), Is.True);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS)[0].Bug.Count, Is.EqualTo(3));
        }

        [Test]
        public void ASecondBugOfOneNodeHasTwo()
        {
            Have(MadeUpBugs.MOSS, Nodes.White);
            Assert.That(Bugs.Catch(Story, MadeUpBugs.MOSS, 1, 0f), Is.True);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS)[0].Bug.Count, Is.EqualTo(2));
        }

        [Test]
        public void NothingIsCaughtWhenTheBoxHasNoRoomForTheKind()
        {
            for (int time = 0; time < BugBox.PLACES; time++)
            {
                Assert.That(Bugs.Catch(Story, MadeUpBugs.MOSS, 3, 0f), Is.True);
            }

            Assert.That(Bugs.Catch(Story, MadeUpBugs.MOSS, 3, 0f), Is.False);
            Assert.That(Bugs.Catch(Story, MadeUpBugs.FERN, 3, 0f), Is.True);
            Assert.That(BugsInTheBox(), Is.EqualTo(BugBox.PLACES + 1));
        }

        [Test]
        public void NoBugIsCaughtWithAllNodes()
        {
            foreach (Nodes left in new[]
                { Nodes.Red, Nodes.Yellow, Nodes.Green, Nodes.Cyan, Nodes.Blue, Nodes.Purple })
            {
                Have(MadeUpBugs.MOSS, Nodes.All & ~left);
            }

            Assert.That(Bugs.Catch(Story, MadeUpBugs.MOSS, 6, 0f), Is.False);
        }

        [Test]
        public void NothingIsCaughtOfAKindThatThereIsNot()
        {
            Assert.That(Bugs.Catch(Story, -1, 2, 0f), Is.False);
            Assert.That(Bugs.Catch(Story, Bug.KINDS, 2, 0f), Is.False);
        }

        [Test]
        public void AWildBugHasTwoNodesOfItsOwnWhateverIsAsked()
        {
            Dictionary<Nodes, double> shares = Shares(() => Caught(Bug.WILD, 7, 3f)?.Nodes);
            Assert.That(shares.Keys, Is.EquivalentTo(PAIRS));
        }

        [Test]
        public void ACaughtBugIsFreeAndInItsPlace()
        {
            BoxedBug large = Have(MadeUpBugs.MOSS, Nodes.All);
            BoxedBug small = Have(MadeUpBugs.MOSS, Nodes.White);
            Bugs.Catch(Story, MadeUpBugs.MOSS, 3, 0f);
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS)[0], Is.SameAs(large));
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS)[2], Is.SameAs(small));
            AreFree(Story.Bugs.Of(MadeUpBugs.MOSS)[1]);
        }

        // What a story without bugs catches; null for nothing.
        private Bug? Caught(int kind, int count, float spread)
        {
            Story = new Story();
            bool isCaught = Bugs.Catch(Story, kind, count, spread);
            Assert.That(BugsInTheBox(), Is.EqualTo(isCaught ? 1 : 0));
            return isCaught ? Story.Bugs.Of(kind).Single().Bug : (Bug?)null;
        }

        // How large a part of many times each answer has; nothing counts as the answer's 0.
        private static Dictionary<T, double> Shares<T>(Func<T?> ask, int times = TIMES)
            where T : struct
        {
            return Enumerable.Range(0, times).GroupBy(_ => ask() ?? default)
                .ToDictionary(one => one.Key, one => one.Count() / (double)times);
        }
    }
}
