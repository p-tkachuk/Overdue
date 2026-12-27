using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>What holds for both kinds of files of a battle.</summary>
    public sealed class BattleFileTests
    {
        private const string SPOT = "{\n\"classname\" \"info_battle_posp\"\n\"uid\" \"12\"\n\"origin\" \"-40 16.5 8\"\n"
            + "\"alisttext\" \"|13*no|14*20000:7\"\n}\n";

        private const string RULE = "sl.hp < 50%, gamevar:@crown = 1\n{\n\tsl.naden > 0\n\t{\n"
            + "\t\t2: (beat nelohp \"RatBite\")\n\t\t1: (range &uid=%74 RatSpit)\n\t}\n}";

        [TestCase("de-DE")]
        [TestCase("tr-TR")]
        public void FilesAreReadTheSameInEveryCountry(string country)
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(country);
            try
            {
                Block block = MadeUpBattleFiles.Block(
                    "\"CLASSNAME\" \"INFO_BATTLE_POSP\"", "\"ORIGIN\" \"-40 16.5 8\"", "\"UID\" \"4\"");
                Assert.That(block.Kind, Is.EqualTo(BlockKind.Spot));
                Assert.That(block.Place, Is.EqualTo(new Vector3(-40f, 16.5f, 8f)));
                Assert.That(block.Number, Is.EqualTo(4));
                Assert.That(MadeUpBattleFiles.Conditions("SL.ISVISIBLE").Single().Topic, Is.EqualTo(Topic.IsSeen));
                Move move = MadeUpBattleFiles.Move("(HIDE)");
                Assert.That(move.Kind, Is.EqualTo(MoveKind.Hide));
                Assert.That(MadeUpBattleFiles.Move("(BEAT NEHIHP)").Aim.Choice, Is.EqualTo(AimChoice.MostHealth));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void TheLastLineNeedsNoEnd()
        {
            BattleLayout layout = MadeUpBattleFiles.Layout(SPOT + MadeUpBattleFiles.ARENA.TrimEnd());
            Assert.That(layout.Blocks.Select(block => block.Number), Is.EqualTo(new[] { 12, 99 }));
            Assert.That(MadeUpBattleFiles.Tactics(RULE).Rules.Single().Inner.Single().Moves.Count, Is.EqualTo(2));
        }

        [Test]
        public void ALayoutThatIsCutOffIsNoneAndLogged()
        {
            string text = SPOT + MadeUpBattleFiles.ARENA.TrimEnd();
            for (int length = 0; length < text.Length; length++)
            {
                var files = new MadeUpBattleFiles();
                Assert.That(files.LayoutOf(text.Substring(0, length)), Is.Null, $"{length} letters");
                Assert.That(files.Logged.Count, Is.EqualTo(1), $"{length} letters");
            }
        }

        [Test]
        public void TacticsThatAreCutOffAreNoneAndLogged()
        {
            for (int length = 1; length < RULE.Length; length++)
            {
                var files = new MadeUpBattleFiles();
                Assert.That(files.TacticsOf(RULE.Substring(0, length)), Is.Null, $"{length} letters");
                Assert.That(files.Logged.Count, Is.EqualTo(1), $"{length} letters");
            }
        }

        // What such a file gives is open. Either it is none, and logged, or it is something.
        [TestCase("\"alisttext\" \"|\"")]
        [TestCase("\"alisttext\" \"|13\"")]
        [TestCase("\"alisttext\" \"|x*no\"")]
        [TestCase("\"origin\" \"\"")]
        [TestCase("\"origin\" \"1 x\"")]
        [TestCase("\"uid\" \"twelve\"")]
        [TestCase("\"uid")]
        public void NoExceptionComesFromAnOddLine(string line)
        {
            var files = new MadeUpBattleFiles();
            BattleLayout layout = files.LayoutOf(
                "{\n\"classname\" \"info_battle_posp\"\n" + line + "\n}\n" + MadeUpBattleFiles.ARENA);
            Assert.That(files.Logged.Count, Is.EqualTo(layout == null ? 1 : 0));
        }

        [TestCase("*")]
        [TestCase("*Rat")]
        [TestCase("*Rat,x")]
        [TestCase("*Rat,3;")]
        [TestCase("")]
        public void NoExceptionComesFromAnOddClass(string name)
        {
            var files = new MadeUpBattleFiles();
            BattleLayout layout = files.LayoutOf("{\n\"classname\" \"" + name + "\"\n}\n" + MadeUpBattleFiles.ARENA);
            Assert.That(files.Logged.Count, Is.EqualTo(layout == null ? 1 : 0));
        }

        [Test]
        public void EachCallReadsAnew()
        {
            var files = new MadeUpBattleFiles();
            Assert.That(files.LayoutOf(MadeUpBattleFiles.ARENA).Blocks.Count, Is.EqualTo(1));
            Assert.That(files.LayoutOf(SPOT + MadeUpBattleFiles.ARENA).Blocks.Count, Is.EqualTo(2));
            Assert.That(files.TacticsOf(RULE).Rules.Count, Is.EqualTo(1));
            Assert.That(files.TacticsOf(RULE + "\n" + RULE).Rules.Count, Is.EqualTo(2));
        }

        [Test]
        public void SeveralThreadsCanAskAtOnce()
        {
            var files = new MadeUpBattleFiles();
            files.Put("battle/cellar/cellar1/cellar1.bed", MadeUpBattleFiles.ARENA);
            files.Put("battle/cellar/cellar2/cellar2.bed", SPOT + SPOT + MadeUpBattleFiles.ARENA);
            files.Put("battle/ai/rat.txt", RULE);
            files.Put("battle/ai/cat.txt", RULE + "\n" + RULE + "\n" + RULE);
            int[] found = ParallelEnumerable.Range(0, 2000).AsOrdered().Select(turn => (turn % 4) switch
            {
                0 => files.LayoutAt("cellar", 1)?.Blocks.Count ?? 0,
                1 => files.TacticsAt("battle/ai/rat.txt")?.Rules.Count ?? 0,
                2 => files.LayoutAt("cellar", 2)?.Blocks.Count ?? 0,
                _ => files.TacticsAt("battle/ai/cat.txt")?.Rules.Count ?? 0,
            }).ToArray();
            Assert.That(found.Where((_, turn) => turn % 4 < 2), Is.All.EqualTo(1));
            Assert.That(found.Where((_, turn) => turn % 4 > 1), Is.All.EqualTo(3));
        }
    }
}
