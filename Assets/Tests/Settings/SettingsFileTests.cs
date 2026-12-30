using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Reading and writing the files of settings: spec.md, 4.</summary>
    public sealed class SettingsFileTests
    {
        private const string EVERYBODYS = MadeUpProgram.EVERYBODYS;
        private const string ANN = "save/Ann/settings.cfg";
        private const string BOB = "save/Bob/settings.cfg";

        private MadeUpProgram program;

        [SetUp]
        public void Begin() =>
            program = new MadeUpProgram("bind w +forward\r\nbind h test_h\r\nset lamp 1\r\ntest_start\r\n");

        [TearDown]
        public void End() => program.Dispose();

        [Test]
        public void TheGamesOwnLinesAreCarriedOutOnceAndAtOnce()
        {
            program.Begin();
            program.Console.Add("test_waits");
            program.Settings.Load("Ann");
            Assert.That(program.Commands.Carried, Is.EqualTo(new[] { "test_start" }));
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo("1"));
            Assert.That(program.Line("h"), Is.EqualTo("test_h"));

            program.Console.Run();
            program.Settings.Load("Bob");
            Assert.That(program.Commands.Carried, Is.EqualTo(new[] { "test_start", "test_waits" }));
        }

        [Test]
        public void NothingIsHeldBackInTheGamesOwnLines()
        {
            program.Files.Write(MadeUpProgram.START, "leave; test_a");
            program.Begin();
            program.Commands.Add("leave", call => program.Console.Wait());
            program.Settings.Load("Ann");
            Assert.That(program.Commands.Carried, Is.EqualTo(new[] { "test_a" }));

            program.Run("test_b; test_c");
            Assert.That(program.Commands.Carried, Is.EqualTo(new[] { "test_a", "test_b", "test_c" }));
        }

        [Test]
        public void SettingsAreReadFromTheGamesFiles()
        {
            program.Files.Write(EVERYBODYS, "set u_gl_gamma \"1.700000\"\r\nset gl_driver \"some\"\r\n");
            program.Files.Write(ANN, "set u_e_sensitivity \"3\"\r\nset u_subtitles \"2\"\r\nbind e \"+forward\"\r\n");
            program.For("Ann");
            Assert.That(program.Settings.User, Is.EqualTo("Ann"));
            Assert.That(program.Settings.Number("u_gl_gamma"), Is.EqualTo(1.7f));
            Assert.That(program.Settings.Text("gl_driver"), Is.EqualTo("some"));
            Assert.That(program.Settings.Text("u_e_sensitivity"), Is.EqualTo("3"));
            Assert.That(program.Settings.Text("u_i_sensitivity"), Is.EqualTo(SettingNames.Start("u_i_sensitivity")));
        }

        [Test]
        public void WhatIsForTheProgramIsInUseAtOnce()
        {
            program.Files.Write(ANN, "set u_subtitles \"2\"\r\nset u_e_cam_lift 50\r\n");
            program.For("Ann");
            Assert.That(program.Settings.Text("subtitles"), Is.EqualTo("2"));
            Assert.That(program.Settings.Text("gl_mode"), Is.EqualTo(SettingNames.Start("u_gl_mode")));
            Assert.That(program.Settings.Text("cam_lift"), Is.Empty);
        }

        [Test]
        public void AUsersFileSaysAllOfHisKeys()
        {
            program.Files.Write(ANN, "bind e \"+forward\"\r\nbind w \"+back\"\r\n");
            program.For("Ann");
            Assert.That(new[] { "e", "w", "UPARROW", "DOWNARROW", "LEFTARROW", "RIGHTARROW", "TAB", "h" }
                .Select(program.Line), Is.EqualTo(new[]
                { "+forward", "+back", "+forward", "+back", "+moveleft", "+moveright", "invoke 980:1", "test_h" }));

            program.Files.Write(BOB, "bind z \"+back\"\r\n");
            program.Settings.Load("Bob");
            Assert.That(new[] { "e", "w", "z" }.Select(program.Line), Is.EqualTo(new[] { "", "", "+back" }));
        }

        [Test]
        public void OurFilesWinOverTheGames()
        {
            program.Files.Write(EVERYBODYS, "set u_gl_gamma 1\nset u_gl_mode 5\n");
            program.Files.Write(ANN, "set u_subtitles 1\nset u_savealways 1\nbind e \"+forward\"\n");
            program.WriteOurs(EVERYBODYS, "set u_gl_gamma 2\n");
            program.WriteOurs(ANN, "set u_subtitles 2\nbind r \"+forward\"\n");
            program.For("Ann");
            string[] names = { "u_gl_gamma", "u_gl_mode", "u_subtitles", "u_savealways" };
            Assert.That(names.Select(program.Settings.Text), Is.EqualTo(new[] { "2", "5", "2", "1" }));
            Assert.That(program.Line("e"), Is.Empty);
            Assert.That(program.Line("r"), Is.EqualTo("+forward"));
        }

        [Test]
        public void TheFilesAreWrittenAsTheGameWritesThem()
        {
            program.Files.Write(ANN, "set u_i_m_yaw \"0.5\"\r\n");
            program.For("Ann");
            program.Settings.Set("u_e_sensitivity", 0.3f);
            program.Settings.Set("u_gl_gamma", 2f);
            program.Settings.Set("gl_driver", "some");
            program.Keys.Choose("+forward", new[] { "MOUSE2", "w", "F3" });
            program.Keys.Choose("+wskill", new[] { "CTRL" });
            program.Keys.Choose("invoke 1000:8", new[] { ";" });
            program.Settings.Save();

            Assert.That(program.Written(EVERYBODYS), Is.EqualTo(
                SettingNames.Lines(true, ("u_gl_gamma", "2")) + "set gl_driver \"some\"\r\n"));
            Assert.That(program.Written(ANN), Is.EqualTo(
                SettingNames.Lines(false, ("u_i_m_yaw", "0.5"), ("u_e_sensitivity", "0.300000"))
                + "bind w \"+forward\"\r\nbind F3 \"+forward\"\r\nbind MOUSE2 \"+forward\"\r\nbind CTRL \"+wskill\"\r\n"
                + "bind SEMICOLON \"invoke 1000:8\"\r\n"));
        }

        [Test]
        public void WhatWasWrittenIsThereTheNextTime()
        {
            program.For("Ann");
            program.Settings.Set("u_gl_gamma", 2.25f);
            program.Settings.Set("u_subtitles", 2f);
            program.Keys.Choose("+forward", new[] { "SEMICOLON", "\\" });
            program.Settings.Save();
            string everybodys = program.Written(EVERYBODYS);
            string anns = program.Written(ANN);

            program.Again().For("Ann");
            Assert.That(program.Settings.Number("u_gl_gamma"), Is.EqualTo(2.25f));
            Assert.That(program.Settings.Text("subtitles"), Is.EqualTo("2"));
            Assert.That(program.Keys.KeysOf("+forward"), Is.EqualTo(new[] { "SEMICOLON", "\\", "" }));
            program.Settings.Save();
            Assert.That(program.Written(EVERYBODYS), Is.EqualTo(everybodys));
            Assert.That(program.Written(ANN), Is.EqualTo(anns));
        }

        [Test]
        public void ANewUserGetsWhatIsInEffect()
        {
            program.Files.Write(ANN, "set u_subtitles 2\nbind e \"+forward\"\n");
            program.For("Ann");
            program.Settings.Load("Bob");
            Assert.That(program.Settings.User, Is.EqualTo("Bob"));
            Assert.That(program.Written(BOB),
                Does.Contain("set u_subtitles \"2\"\r\n").And.Contain("bind e \"+forward\"\r\n"));
            Assert.That(program.Written(EVERYBODYS), Is.Not.Null);
        }

        [Test]
        public void AUserWithAFileIsNotWrittenByBeingTaken()
        {
            program.Files.Write(ANN, "set u_subtitles 2\n");
            program.For("Ann");
            Assert.That(program.Written(ANN), Is.Null);
        }

        [Test]
        public void TheLastUserIsWrittenBeforeAnotherIsTaken()
        {
            program.Files.Write(ANN, "set u_subtitles 1\n");
            program.Files.Write(BOB, "set u_subtitles 2\n");
            program.For("Ann");
            program.Settings.Set("u_savealways", 1f);
            program.Settings.Set("u_gl_mode", 6f);
            program.Settings.Load("Bob");

            Assert.That(program.Written(ANN), Does.Contain("\"1\"\r\nset u_subtitles \"1\"\r\n"));
            Assert.That(program.Settings.Text("u_subtitles"), Is.EqualTo("2"));
            Assert.That(program.Settings.Text("u_savealways"), Is.EqualTo("1"), "Bob's file does not say it.");
            Assert.That(program.Settings.Text("u_gl_mode"), Is.EqualTo("6"));
        }

        [Test]
        public void TheSameUserAgainChangesNothing()
        {
            program.Files.Write(ANN, "set u_subtitles 1\n");
            program.For("Ann");
            program.Settings.Set("u_subtitles", "2");
            program.Settings.Load("Ann");
            Assert.That(program.Settings.Text("u_subtitles"), Is.EqualTo("2"));
        }

        [Test]
        public void AUsersKeysAreForTheFirstSet()
        {
            program.For("Ann");
            program.Run("pushbind; unbindall");

            program.Files.Write(BOB, "bind r \"+forward\"\n");
            program.Settings.Load("Bob");
            Assert.That(program.Line("r"), Is.Empty);
            Assert.That(program.Keys.InUse, Is.EqualTo(1));
            program.Run("popbind");
            Assert.That(program.Line("r"), Is.EqualTo("+forward"));
        }

        [Test]
        public void ThereMayBeNoFilesAtAll()
        {
            program.Dispose();
            program = new MadeUpProgram().For("Ann");
            Assert.That(program.Written(EVERYBODYS), Is.EqualTo(SettingNames.Lines(true) + "set gl_driver \"\"\r\n"));
            Assert.That(program.Written(ANN), Is.EqualTo(SettingNames.Lines(false)));
        }

        [Test]
        public void WhatCannotBeWrittenIsALineInTheLog()
        {
            program.Block();
            program.For("Ann");
            program.Settings.Set("u_subtitles", 2f);
            program.Settings.Save();
            Assert.That(program.Log, Is.Not.Empty);
            Assert.That(program.Settings.Text("u_subtitles"), Is.EqualTo("2"));
        }

        [Test]
        public void TheOldFileIsThereUntilTheNewOneIsWhole()
        {
            const string OLD = "set u_subtitles 2\n";
            program.WriteOurs(ANN, OLD);
            program.For("Ann");

            // The new one is made beside it, which cannot be done now.
            string beside = Path.Combine(program.Folder, ANN + ".new");
            Directory.CreateDirectory(beside);
            program.Settings.Set("u_subtitles", 1f);
            program.Settings.Save();
            Assert.That(program.Written(ANN), Is.EqualTo(OLD));
            Assert.That(program.Log, Is.Not.Empty);

            Directory.Delete(beside);
            program.Settings.Save();
            Assert.That(program.Written(ANN), Does.Contain("set u_subtitles \"1"));
            Assert.That(
                Directory.GetFiles(Path.GetDirectoryName(beside)), Has.Length.EqualTo(1), "Nothing is left over.");
        }

        [Test]
        public void FilesThatCannotBeReadAreLinesInTheLog()
        {
            program.Files.Write(ANN, "set u_subtitles 2\n");
            program.Files.Broken.UnionWith(new[] { MadeUpProgram.START, EVERYBODYS, ANN, "configs/some.cfg" });
            program.Begin();
            program.Settings.Load("Ann");
            int lines = program.Log.Count;
            Assert.That(lines, Is.GreaterThanOrEqualTo(3));
            Assert.That(program.Settings.User, Is.EqualTo("Ann"));
            Assert.That(program.Settings.Text("u_subtitles"), Is.EqualTo(SettingNames.Start("u_subtitles")));
            Assert.That(program.Written(ANN), Is.Null, "It may be read the next time.");

            program.Run("exec some; test_b");
            Assert.That(program.Log.Count, Is.GreaterThan(lines));
            Assert.That(program.Commands.Carried, Is.EqualTo(new[] { "test_b" }));
        }

        // Another program holds it so that it can be written and replaced, but not read.
        private FileStream Unread(string path) => File.Open(Path.Combine(program.Folder, path), FileMode.Open,
            FileAccess.Read, FileShare.Write | FileShare.Delete);

        [Test]
        public void OurFileThatCannotBeReadIsNotWrittenAnew()
        {
            program.WriteOurs(ANN, "set u_subtitles 2\n");
            program.Begin();
            using (Unread(ANN))
            {
                program.Settings.Load("Ann");
                Assert.That(program.Log, Is.Not.Empty);
            }

            Assert.That(program.Written(ANN), Is.EqualTo("set u_subtitles 2\n"));
            program.Settings.Load("Bob");
            Assert.That(program.Written(ANN), Is.EqualTo("set u_subtitles 2\n"), "nor as another user comes");
            program.Settings.Load("Ann");
            Assert.That(program.Settings.Text("u_subtitles"), Is.EqualTo("2"));
        }

        [Test]
        public void AFileThatCouldNotBeReadIsWrittenWhenSomebodyAsksForIt()
        {
            program.WriteOurs(ANN, "set u_subtitles 2\n");
            program.Begin();
            using (Unread(ANN))
            {
                program.Settings.Load("Ann");
            }

            program.Settings.Set("u_subtitles", "1");
            program.Settings.Save();
            Assert.That(program.Written(ANN), Does.Contain("set u_subtitles \"1\""));
        }

        [Test]
        public void ANewUserLeavesTheFileOfAllUsersThatCannotBeRead()
        {
            program.WriteOurs(EVERYBODYS, "set u_gl_mode 5\n");
            program.Begin();
            using (Unread(EVERYBODYS))
            {
                program.Settings.Load("Ann");
            }

            Assert.That(program.Written(EVERYBODYS), Is.EqualTo("set u_gl_mode 5\n"));
            Assert.That(program.Written(ANN), Is.Not.Null);
        }

        [Test]
        public void NothingIsWrittenBeforeAUserIsTaken()
        {
            program.Begin();
            program.Settings.Save();
            Assert.That(Directory.Exists(program.Folder), Is.False);
            Assert.That(program.Settings.User, Is.Null);
        }

        [Test]
        public void TheUsersAreTheFoldersOfBothPlaces()
        {
            program.Files.Write(EVERYBODYS, "");
            program.Files.Write("save/Cid/save.1", "");
            program.Files.Write("save/Ann/save.1", "");
            program.Files.Write("save/no.body/save.1", "");
            program.WriteOurs("save/ann/settings.cfg", "");
            program.WriteOurs("save/Dora/settings.cfg", "");
            program.WriteOurs(EVERYBODYS, "");
            program.For("Bob");
            Assert.That(program.Settings.Users().Select(name => name.ToLowerInvariant()),
                Is.EqualTo(new[] { "ann", "bob", "cid", "dora" }));
            Assert.That(program.Settings.Users(), Does.Contain("Cid"));
        }

        [TestCase("Ann + Bob", true)]
        [TestCase("Ann", true)]
        [TestCase("a", true)]
        [TestCase("Mr. X", false)]
        [TestCase("Ann & Bob_2", true)]
        [TestCase("12345678901234567890123456789012", true)]
        [TestCase("123456789012345678901234567890123", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        [TestCase("Global", false)]
        [TestCase("a/b", false)]
        [TestCase("a\\b", false)]
        [TestCase("a:b", false)]
        [TestCase("a*b", false)]
        [TestCase("a?b", false)]
        [TestCase("a\"b", false)]
        [TestCase("a%b", false)]
        [TestCase("a^b", false)]
        [TestCase("a<b", false)]
        [TestCase("a>b", false)]
        [TestCase("a|b", false)]
        [TestCase("Ann ", false)]
        [TestCase(" ", false)]
        [TestCase("a\tb", false)]
        [TestCase("nul", false)]
        [TestCase("COM1", false)]
        [TestCase("nully", true)]
        public void AUserCanBeCalledThat(string name, bool can)
        {
            program.Begin();
            Assert.That(program.Settings.IsUserName(name), Is.EqualTo(can));
            if (!can)
            {
                Assert.That(() => program.Settings.Load(name), Throws.InstanceOf<ArgumentException>());
                Assert.That(program.Settings.User, Is.Null);
            }
        }
    }
}
