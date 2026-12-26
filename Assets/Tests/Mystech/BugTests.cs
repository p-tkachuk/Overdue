using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What bugs are, what they put out and which lines they have.</summary>
    public sealed class BugTests : MystechTestBase
    {
        [Test]
        public void KindsComeFromTheTextsAndTheTable()
        {
            Assert.That(Bugs.Kinds.Count, Is.EqualTo(Bug.KINDS));
            BugKind rust = Bugs.Kinds[MadeUpBugs.RUST];
            Assert.That(
                (rust.Name, rust.Code, rust.Opposite, rust.Output),
                Is.EqualTo(("RustBug", "rasp", (int?)MadeUpBugs.CLAY, 6)));
            Assert.That(Bugs.Kinds[Bug.WILD].Opposite, Is.Null);
        }

        [Test]
        public void AKindIsFoundByItsNameInAnyCase()
        {
            Assert.That(Bugs.KindOf("TARBUG"), Is.EqualTo(MadeUpBugs.TAR));
            Assert.That(Bugs.KindOf("AnyBug"), Is.EqualTo(Bug.WILD));
            Assert.That(Bugs.KindOf("Tar"), Is.Null);
            Assert.That(Bugs.KindOf(null), Is.Null);
        }

        [TestCase(MadeUpBugs.MOSS, 0, 0f)]
        [TestCase(MadeUpBugs.MOSS, 3, 1.75f)]
        [TestCase(MadeUpBugs.CLAY, 6, 1.25f)]
        [TestCase(MadeUpBugs.TAR, 1, 1.25f)]
        [TestCase(Bug.WILD, 0, 2f)]
        [TestCase(Bug.WILD, 5, 2f)]
        public void ANodeChangesWhatABugPutsOut(int kind, int node, float expected) =>
            Assert.That(Bugs.Multiplier(new Bug(kind, Nodes.White), node), Is.EqualTo(expected));

        [TestCase(MadeUpBugs.MOSS, Nodes.White, 3, 7)]
        [TestCase(MadeUpBugs.MOSS, Nodes.All, 3, 49)]
        [TestCase(MadeUpBugs.MOSS, Nodes.All, 0, 0)]
        [TestCase(MadeUpBugs.SILT, Nodes.White | Nodes.Cyan | Nodes.Blue, 1, 42)]
        // 3 of 10 each, and a quarter of that is 7.5.
        [TestCase(MadeUpBugs.TAR, Nodes.White | Nodes.Red | Nodes.Blue, 4, 7)]
        public void OutputGrowsWithTheNodesOfTheBug(int kind, Nodes nodes, int node, int expected) =>
            Assert.That(Bugs.Output(new Bug(kind, nodes), node), Is.EqualTo(expected));

        [Test]
        public void AWildBugPutsOutAsIfItHadEveryNode() =>
            Assert.That(Bugs.Output(new Bug(Bug.WILD, RED), 2), Is.EqualTo(56));

        [Test]
        public void ALineJoinsTheMiddleAndTheOnlyOtherNode()
        {
            BugLine line = Bugs.Lines(new Bug(MadeUpBugs.FERN, GREEN)).Single();
            Assert.That((line.Number, line.From, line.To), Is.EqualTo((8, 0, 3)));
        }

        [Test]
        public void ABugOfOneNodeHasNoLine() =>
            Assert.That(Bugs.Lines(new Bug(MadeUpBugs.FERN, Nodes.White)), Is.Empty);

        [Test]
        public void ALineIsLeftOutWhereBothNodesHaveOneAlready()
        {
            // White to red comes first, then red to yellow as yellow has none yet. White to yellow is not needed then.
            var bug = new Bug(MadeUpBugs.FERN, Nodes.Red | Nodes.Yellow);
            Assert.That(Bugs.Lines(bug).Select(one => one.Number), Is.EqualTo(new[] { 6, 0 }));
        }

        [Test]
        public void ALargeBugHasItsLinesInTheOrderOfTheTable()
        {
            var bug = new Bug(MadeUpBugs.FERN, Nodes.All & ~Nodes.Green);
            Assert.That(Bugs.Lines(bug).Select(one => one.Number), Is.EqualTo(new[] { 6, 0, 4, 9 }));
        }

        [Test]
        public void AWildBugHasTheLinesOfAllNodes() => Assert.That(
            Bugs.Lines(new Bug(Bug.WILD, RED)).Select(one => one.Number), Is.EqualTo(new[] { 6, 0, 2, 4 }));
    }
}
