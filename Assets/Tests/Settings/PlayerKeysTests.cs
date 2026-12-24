using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>The player's own keys, those he chooses among them: spec.md, 6.</summary>
    public sealed class PlayerKeysTests
    {
        private const string FILE = "save/Ann/settings.cfg";
        private const string START =
            "unbindall\r\nbind w +forward // walk\r\nbind UPARROW +forward\r\nbind TAB invoke 980:1\r\n"
            + "bind CTRL \"+wskill\"\r\nbind MOUSE3 selectforward\r\nbind SPACE selectforward\r\nbind h test_h\r\n";

        private MadeUpProgram program;

        [SetUp]
        public void Begin() => program = new MadeUpProgram(START).For("Ann");

        [TearDown]
        public void End() => program.Dispose();

        [Test]
        public void TheseLinesCanBeChosenKeysFor() => Assert.That(program.Keys.Choosable, Is.EqualTo(new[]
        {
            "+forward", "+moveleft", "+moveright", "+back", "+wskill", "invoke 1000:8", "invoke 980:1", "selectforward",
        }));

        [Test]
        public void ALineHasTwoKeysAndAButton()
        {
            Assert.That(Keys("+forward"), Is.EqualTo("w - -"));
            Assert.That(Keys("+WSkill"), Is.EqualTo("CTRL - -"));
            Assert.That(Keys("invoke 980:1"), Is.EqualTo("- - -"));
            Assert.That(Keys("selectforward"), Is.EqualTo("SPACE - MOUSE3"));
            Assert.That(Keys("test_h"), Is.EqualTo("- - -"));
        }

        [Test]
        public void OfManyKeysThoseWithTheLowestNumbersCount()
        {
            WithFile(
                "bind F2 +back; bind z +BACK; bind HOME +back; bind MOUSE2 +back; bind b \"+back\"; bind y +back 2");
            Assert.That(Keys("+back"), Is.EqualTo("b z MOUSE2"));
        }

        [Test]
        public void ChosenKeysTakeTheLineFromTheOthers()
        {
            program.Keys.Choose("+forward", new[] { "e", "", "MOUSE3" });
            Assert.That(Keys("+forward"), Is.EqualTo("e - MOUSE3"));
            Assert.That(Lines("w", "e", "MOUSE3", "UPARROW"),
                Is.EqualTo(new[] { "", "+forward", "+forward", "+forward" }));
        }

        [Test]
        public void AStorysLinesAndThePlayersLoseEachTheirOwn()
        {
            program.Run("bind w test_door; bind i +forward");
            program.Keys.Choose("+forward", new[] { "e" });
            Assert.That(Lines("w", "i", "e"), Is.EqualTo(new[] { "test_door", "", "+forward" }));

            program.Keys.Restore();
            Assert.That(Lines("w", "i", "e"), Is.EqualTo(new[] { "", "", "+forward" }));
        }

        [Test]
        public void AKeyCanBeChosenThatHadAnotherLine()
        {
            program.Keys.Choose("+back", new[] { "w", "h" });
            program.Keys.Choose("+forward", new string[0]);
            Assert.That(Keys("+back"), Is.EqualTo("h w -"));
            Assert.That(Keys("+forward"), Is.EqualTo("- - -"));
        }

        [TestCase("+forward", "UPARROW")]
        [TestCase("+moveleft", "LEFTARROW")]
        [TestCase("+moveright", "RIGHTARROW")]
        [TestCase("+back", "DOWNARROW")]
        [TestCase("invoke 980:1", "TAB")]
        public void AFixedKeyComesBackWithEveryChoice(string line, string key)
        {
            WithFile("bind " + key + " test_h");
            Assert.That(program.Line(key), Is.EqualTo("test_h"));
            program.Keys.Choose(line, new[] { "k" });
            Assert.That(Lines(key, "k"), Is.EqualTo(new[] { line, line }));
            Assert.That(Keys(line), Is.EqualTo("k - -"));
        }

        [Test]
        public void TheKeysOfTheGamesOwnFileAreRemembered()
        {
            program.Keys.Choose("+forward", new[] { "e" });
            program.Keys.Choose("selectforward", new string[0]);
            Assert.That(Join(program.Keys.FirstKeysOf("+forward")), Is.EqualTo("w - -"));
            Assert.That(Join(program.Keys.FirstKeysOf("selectforward")), Is.EqualTo("SPACE - MOUSE3"));
        }

        [Test]
        public void TheGamesOwnKeysAreNotThoseOfTheUsersFile()
        {
            WithFile("bind e \"+forward\"\r\n");
            Assert.That(Keys("+forward"), Is.EqualTo("e - -"));
            Assert.That(Join(program.Keys.FirstKeysOf("+forward")), Is.EqualTo("w - -"));
        }

        [Test]
        public void WhatAStoryBindsIsNotThePlayers()
        {
            program.Run("bind w test_door; bind i +forward");
            Assert.That(Lines("w", "i"), Is.EqualTo(new[] { "test_door", "+forward" }));
            Assert.That(Keys("+forward"), Is.EqualTo("w - -"));

            program.Settings.Save();
            Assert.That(program.Written(FILE), Does.Contain("bind w \"+forward\"\r\n").And.Not.Contain("bind i"));
        }

        [Test]
        public void WhatAToolBindsIsNotThePlayers()
        {
            program.Keys.Bind("w", "");
            program.Settings.Save();
            Assert.That(program.Written(FILE), Does.Contain("bind w \"+forward\"\r\n"));
        }

        [Test]
        public void ANewStoryHasThePlayersKeys()
        {
            program.Keys.Choose("+back", new[] { "z" });
            program.Run("bind w test_door; unbind TAB; bind h test_other; bind i test_new");
            program.Run("pushbind; unbindall; bind z test_game; pushbind");
            program.Keys.Restore();
            Assert.That(program.Keys.InUse, Is.Zero);
            Assert.That(Lines("w", "TAB", "h", "z", "i"),
                Is.EqualTo(new[] { "+forward", "invoke 980:1", "test_h", "+back", "" }));

            program.Run("popbind");
            Assert.That(program.Line("w"), Is.EqualTo("+forward"));
        }

        [Test]
        public void AChoiceCountsAtOnceInTheFirstSetAndForGood()
        {
            program.Run("bind e test_door; pushbind; unbindall; bind w test_game");
            program.Keys.Choose("+forward", new[] { "e" });
            Assert.That(Keys("+forward"), Is.EqualTo("e - -"));
            Assert.That(Lines("w", "e"), Is.EqualTo(new[] { "test_game", "" }));

            program.Run("popbind");
            Assert.That(Lines("w", "e"), Is.EqualTo(new[] { "", "+forward" }));
            program.Keys.Restore();
            Assert.That(Lines("w", "e"), Is.EqualTo(new[] { "", "+forward" }));
        }

        [Test]
        public void AnotherUsersKeysLeaveOtherLinesOfAStory()
        {
            program.Run("bind i test_door; bind r test_door");
            program.Files.Write("save/Bob/settings.cfg", "bind r \"+forward\"\n");
            program.Settings.Load("Bob");
            Assert.That(Lines("i", "r", "w"), Is.EqualTo(new[] { "test_door", "+forward", "" }));

            program.Keys.Restore();
            Assert.That(Lines("i", "r", "w"), Is.EqualTo(new[] { "", "+forward", "" }));
        }

        // Another program, in which the user has such a file.
        private void WithFile(string content)
        {
            program.Dispose();
            program = new MadeUpProgram(START);
            program.Files.Write(FILE, content);
            program.For("Ann");
        }

        private string Keys(string line) => Join(program.Keys.KeysOf(line));

        private static string Join(IReadOnlyList<string> keys)
        {
            Assert.That(keys.Count, Is.EqualTo(3));
            return string.Join(" ", keys.Select(key => key.Length > 0 ? key : "-"));
        }

        private string[] Lines(params string[] keys) => System.Array.ConvertAll(keys, program.Line);
    }
}
