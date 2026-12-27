using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Layouts of battles.</summary>
    public sealed class BattleLayoutTests
    {
        private const string SPOT = "\"classname\" \"info_battle_posp\"";
        private const string FIGHTER = "\"classname\" \"Tall Rat\"";

        [Test]
        public void TheFileIsFoundByTheMapAndTheNumber()
        {
            var files = new MadeUpBattleFiles();
            files.Put("battle/cellar/cellar1/cellar1.bed", MadeUpBattleFiles.ARENA);
            files.Put("battle/cellar/cellar12/cellar12.bed", MadeUpBattleFiles.ARENA + MadeUpBattleFiles.ARENA);
            Assert.That(files.LayoutAt("cellar", 1).Blocks.Count, Is.EqualTo(1));
            Assert.That(files.LayoutAt("Cellar", 12).Blocks.Count, Is.EqualTo(2));
            Assert.That(files.LayoutAt("cellar", 2), Is.Null);
            Assert.That(files.Logged, Is.Empty);
        }

        [Test]
        public void BlocksHaveTheirKindAndStayInTheirOrder()
        {
            BattleLayout layout = MadeUpBattleFiles.Layout(
                $"{{\n{FIGHTER}\n}}\n\n{{\n{SPOT}\n}}\n{MadeUpBattleFiles.ARENA}{{\n{SPOT}\n}}\n");
            Assert.That(layout.Blocks.Select(block => block.Kind), Is.EqualTo(
                new[] { BlockKind.Fighter, BlockKind.Spot, BlockKind.Arena, BlockKind.Spot }));
            Assert.That(layout.Arena, Is.SameAs(layout.Blocks[2]));
            Assert.That(layout.Arena.Number, Is.EqualTo(99));
        }

        [Test]
        public void ANumberIsWholeAndZeroWhenNoneIsWritten()
        {
            Assert.That(MadeUpBattleFiles.Block(SPOT, "\"uid\" \"1207\"").Number, Is.EqualTo(1207));
            Assert.That(MadeUpBattleFiles.Block(FIGHTER).Number, Is.EqualTo(0));
        }

        [Test]
        public void ABlockHasNothingOfTheOneBefore()
        {
            BattleLayout layout = MadeUpBattleFiles.Layout(
                $"{{\n{SPOT}\n\"uid\" \"5\"\n\"origin\" \"1 2 3\"\n\"angles\" \"4 5 6\"\n"
                + $"\"alisttext\" \"|13*no\"\n}}\n{{\n{SPOT}\n}}\n{MadeUpBattleFiles.ARENA}");
            Block block = layout.Blocks[1];
            Assert.That(block.Number, Is.EqualTo(0));
            Assert.That(block.Place, Is.EqualTo(Vector3.Zero));
            Assert.That(block.Angles, Is.EqualTo(Vector3.Zero));
            Assert.That(block.Ways, Is.Empty);
            Assert.That(block.Words.Count, Is.EqualTo(1));
        }

        [Test]
        public void TwoBlocksCanHaveTheSameNumber()
        {
            string block = $"{{\n{SPOT}\n\"uid\" \"5\"\n}}\n";
            BattleLayout layout = MadeUpBattleFiles.Layout(block + block + MadeUpBattleFiles.ARENA);
            Assert.That(layout.Blocks.Select(one => one.Number), Is.EqualTo(new[] { 5, 5, 99 }));
        }

        [Test]
        public void APlaceHasThreeNumbersWithBlanksRoundThem()
        {
            Block block = MadeUpBattleFiles.Block(
                SPOT, "\"origin\" \" -40  16.5 8\"", "\"angles\" \"   0  -90  12.25\"");
            Assert.That(block.Place, Is.EqualTo(new Vector3(-40f, 16.5f, 8f)));
            Assert.That(block.Angles, Is.EqualTo(new Vector3(0f, -90f, 12.25f)));
        }

        [Test]
        public void EveryKeyIsAmongTheWordsAsItIsWritten()
        {
            Block block = MadeUpBattleFiles.Block(
                SPOT, "\"origin\" \"  1 2   3\"", "\"uid\" \"007\"", "\"alisttext\" \"|13*no\"",
                "\"Own_Key\" \"Two  Words\"");
            Assert.That(block.Words.Count, Is.EqualTo(5));
            Assert.That(block.Word("classname"), Is.EqualTo("info_battle_posp"));
            Assert.That(block.Word("origin"), Is.EqualTo("  1 2   3"));
            Assert.That(block.Word("uid"), Is.EqualTo("007"));
            Assert.That(block.Word("alisttext"), Is.EqualTo("|13*no"));
            Assert.That(block.Word("own_KEY"), Is.EqualTo("Two  Words"));
            Assert.That(block.Word("elsewhere"), Is.Empty);
        }

        [Test]
        public void KindsAndKeysAreFoundWithoutCase()
        {
            Block block = MadeUpBattleFiles.Block("\"ClassName\" \"Info_Battle_Posp\"", "\"UID\" \"4\"");
            Assert.That(block.Kind, Is.EqualTo(BlockKind.Spot));
            Assert.That(block.Number, Is.EqualTo(4));
        }

        [Test]
        public void TwoStrokesHideTheRestOfTheLine()
        {
            BattleLayout layout = MadeUpBattleFiles.Layout(
                "// THE CELLAR \"uid\" \"3\"\n{\n" + FIGHTER + "\n// \"uid\" \"3\"\n\"message\" \"monster\" // \"x\" \"y\"\n}\n"
                + MadeUpBattleFiles.ARENA);
            Assert.That(layout.Blocks.Count, Is.EqualTo(2));
            Assert.That(layout.Blocks[0].Number, Is.EqualTo(0));
            Assert.That(layout.Blocks[0].Words.Keys, Is.EquivalentTo(new[] { "classname", "message" }));
        }

        [Test]
        public void ABraceCountsAlsoBehindTwoStrokes()
        {
            BattleLayout layout = MadeUpBattleFiles.Layout(
                $"// THE CELLAR{{\n{FIGHTER}\n\"uid\" \"3\"\n}}\n{MadeUpBattleFiles.ARENA}");
            Assert.That(layout.Blocks.Select(block => block.Number), Is.EqualTo(new[] { 3, 99 }));
        }

        [Test]
        public void LinesCanEndWithACarriageReturn()
        {
            string text = $"{{\n{SPOT}\n\"uid\" \"4\"\n\"alisttext\" \"|13*no\"\n}}\n\n{MadeUpBattleFiles.ARENA}\n";
            Block block = MadeUpBattleFiles.Layout(text.Replace("\n", "\r\n")).Blocks[0];
            Assert.That(block.Number, Is.EqualTo(4));
            Assert.That(block.Word("alisttext"), Is.EqualTo("|13*no"));
            Assert.That(block.Ways.Single().Entry, Is.Null);
        }

        [Test]
        public void WaysLeadToSpotsByWalkingOrByAnEntry()
        {
            Block block = MadeUpBattleFiles.Block(SPOT, "\"alisttext\" \"|14*20000:7|13*no|12*no\"");
            Assert.That(block.Ways.Select(way => way.To), Is.EqualTo(new[] { 14, 13, 12 }));
            Assert.That(block.Ways.Select(way => way.Entry), Is.EqualTo(new[] { "20000:7", null, null }));
        }

        [Test]
        public void WithoutWaysAndRecordsTheListsAreEmpty()
        {
            Block spot = MadeUpBattleFiles.Block(SPOT);
            Assert.That(spot.Ways, Is.Empty);
            Assert.That(spot.Records, Is.Empty);
            Assert.That(MadeUpBattleFiles.Block(FIGHTER).Ways, Is.Empty);
            Assert.That(MadeUpBattleFiles.Layout(MadeUpBattleFiles.ARENA).Arena.Records, Is.Empty);
        }

        [Test]
        public void AFighterIsOfTheRecordOfItsClass()
        {
            Block block = MadeUpBattleFiles.Block(FIGHTER);
            Assert.That(block.Records, Is.EqualTo(new[] { "Tall Rat" }));
        }

        [Test]
        public void AFighterCanBeOneOfSeveral()
        {
            Block block = MadeUpBattleFiles.Block("\"classname\" \"*Tall Rat,3;Rat,1\"");
            Assert.That(block.Kind, Is.EqualTo(BlockKind.Fighter));
            Assert.That(block.Records, Is.EqualTo(new[] { "Tall Rat", "Tall Rat", "Tall Rat", "Rat" }));
            Assert.That(block.Word("classname"), Is.EqualTo("*Tall Rat,3;Rat,1"));
        }

        [Test]
        public void LettersBeyondTheAlphabetAreKept()
        {
            Block block = MadeUpBattleFiles.Block(FIGHTER, "\"message\" \"Caf\u00e9\"");
            Assert.That(block.Word("message"), Is.EqualTo("Caf\u00e9"));
        }

        [TestCase("{\n\"classname\" \"info_battle_posp\"\n}\n", TestName = "ALayoutWithoutAnArenaIsBroken")]
        [TestCase("{\n\"uid\" \"4\"\n}\n" + MadeUpBattleFiles.ARENA, TestName = "ABlockWithoutAClassIsBroken")]
        [TestCase(MadeUpBattleFiles.ARENA + "{\n\"classname\" \"Rat\"\n", TestName = "ABlockWithoutAnEndIsBroken")]
        public void ABrokenLayoutIsNoneAndLogged(string text)
        {
            var files = new MadeUpBattleFiles();
            Assert.That(files.LayoutOf(text), Is.Null);
            Assert.That(files.Logged.Count, Is.EqualTo(1));
            Assert.That(files.Logged[0], Does.Contain("cellar2.bed"));
        }
    }
}
