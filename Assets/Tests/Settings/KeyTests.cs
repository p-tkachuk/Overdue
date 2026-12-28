using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Keys, their lines and their sets: spec.md, 5.</summary>
    public sealed class KeyTests
    {
        private MadeUpProgram program;

        [SetUp]
        public void Begin() => program = new MadeUpProgram().Begin();

        [TearDown]
        public void End() => program.Dispose();

        private List<string> Carried => program.Commands.Carried;

        [Test]
        public void AKeySendsItsLineWhenItGoesDown()
        {
            program.Run("bind F1 \"test one; test_b\"; bind h test  two \"three four\"");
            Assert.That(program.Line("f1"), Is.EqualTo("test one; test_b"));
            Assert.That(program.Line("H"), Is.EqualTo("test two three four"));

            Tap("f1");
            Tap("h");
            Assert.That(Carried, Is.EqualTo(new[] { "test|one", "test_b", "test|two|three|four" }));
        }

        [Test]
        public void AKeyThatIsDownAlreadySendsItsLineAgainUnlessItIsForHolding()
        {
            program.Run("alias +scan test_on; alias -scan test_off; bind h test_a; bind j +scan");
            program.Keys.Press("h");
            program.Keys.Press("H");
            program.Keys.Press("j");
            program.Keys.Press("j");
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_a", "test_on" }));

            program.Run("bind h +scan; bind j test_b");
            program.Keys.Press("h");
            program.Keys.Press("j");
            program.Keys.Release("h");
            program.Keys.Release("j");
            program.Console.Run();
            Assert.That(Carried.Skip(3), Is.EqualTo(new[] { "test_b", "test_off" }), "The first line counts.");
        }

        [Test]
        public void AKeyWithoutALineDoesNothing()
        {
            program.Run("bind h test; unbind h; bind j test; bind j \"\"; bind k test; unbindall; bind l");
            Assert.That(Lines("h", "j", "k", "l", "m"), Is.All.Empty);
            foreach (string key in new[] { "h", "j", "k", "l", "m", "nokey", "" })
            {
                Tap(key);
            }

            Assert.That(Carried, Is.Empty);
        }

        [Test]
        public void ACapitalLetterIsTheSmallOne()
        {
            program.Run("bind A test_a");
            Assert.That(program.Keys.Line(0, 'a'), Is.EqualTo("test_a"));
            Assert.That(program.Keys.Line(0, 'A'), Is.Empty);
            Tap("a");
            Tap("A");
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_a" }));
        }

        [Test]
        public void ALineWithAPlusIsSentWithAMinusWhenTheKeyIsLetGo()
        {
            program.Run("alias +scan \"test_scan 1\"; alias -scan \"test_scan 0\"; bind h +scan; bind j \"+scan\"");
            program.Keys.Press("h");
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_scan|1" }));

            program.Keys.Release("h");
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_scan|1", "test_scan|0" }));
        }

        [Test]
        public void AReleaseGoesByTheLineThatThePressSent()
        {
            program.Run("alias +scan \"test_scan 1\"; alias -scan \"test_scan 0\"; bind h +scan; bind j test_other");
            program.Keys.Press("h");
            program.Keys.Press("j");
            program.Run("pushbind; unbindall; bind h test_new; bind j +scan");
            program.Keys.Release("h");
            program.Keys.Release("j");
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_scan|1", "test_other", "test_scan|0" }));
        }

        [Test]
        public void AReleaseWithoutAPressDoesNothing()
        {
            program.Run("alias -scan \"test_scan 0\"; bind h +scan");
            program.Keys.Release("h");
            program.Console.Run();
            Assert.That(Carried, Is.Empty);
        }

        [Test]
        public void ASetIsCopiedAndPutBack()
        {
            program.Run("bind h test_h; bind j test_j");
            program.Run("pushbind; unbind h; bind k test_k");
            Assert.That(program.Keys.InUse, Is.EqualTo(1));
            Assert.That(Lines("h", "j", "k"), Is.EqualTo(new[] { "", "test_j", "test_k" }));

            program.Run("popbind");
            Assert.That(program.Keys.InUse, Is.Zero);
            Assert.That(Lines("h", "j", "k"), Is.EqualTo(new[] { "test_h", "test_j", "" }));
        }

        [Test]
        public void ThereAreFourSetsAtMostAndOneAtLeast()
        {
            program.Run("bind h test_0");
            for (int set = 1; set < 4; set++)
            {
                Assert.That(program.Keys.Push());
                program.Keys.Bind("h", "test_" + set);
            }

            Assert.That(program.Keys.Push(), Is.False);
            program.Run("pushbind");
            Assert.That(program.Log, Has.Count.EqualTo(1));
            Assert.That(program.Keys.InUse, Is.EqualTo(3));
            Assert.That(program.Line("h"), Is.EqualTo("test_3"));

            program.Run("popbind; popbind; popbind; popbind; popbind");
            Assert.That(program.Log, Has.Count.EqualTo(3));
            Assert.That(program.Keys.InUse, Is.Zero);
            Assert.That(program.Line("h"), Is.EqualTo("test_0"));
        }

        [Test]
        public void ASetCanBeTakenAwayFromUnderAnother()
        {
            program.Keys.Bind("h", "test_0");
            program.Keys.Push();
            program.Keys.Bind("h", "test_1");
            program.Keys.Push();
            program.Keys.Bind("h", "test_2");

            program.Keys.Remove(1);
            Assert.That(program.Keys.InUse, Is.EqualTo(1));
            Assert.That(program.Line("h"), Is.EqualTo("test_2"));

            program.Keys.Remove(0);
            program.Keys.Remove(2);
            program.Keys.Remove(1);
            Assert.That(program.Keys.InUse, Is.Zero);
            Assert.That(program.Line("h"), Is.EqualTo("test_0"));
        }

        [TestCase("TAB", 9)]
        [TestCase("SPACE", 32)]
        [TestCase("\\", 92)]
        [TestCase("w", 119)]
        [TestCase("7", 55)]
        [TestCase(";", 59)]
        [TestCase("SEMICOLON", 59)]
        [TestCase("BACKSPACE", 127)]
        [TestCase("RIGHTARROW", 131)]
        [TestCase("CTRL", 133)]
        [TestCase("F10", 144)]
        [TestCase("PGDN", 149)]
        [TestCase("KP_5", 164)]
        [TestCase("KP_PLUS", 174)]
        [TestCase("MOUSE2", 201)]
        [TestCase("MWHEELUP", 240)]
        [TestCase("PAUSE", 255)]
        public void SavesFindAKeyByItsNumber(string key, int number)
        {
            program.Keys.Bind(key, "test_first");
            program.Keys.Push();
            program.Keys.Bind(key.ToLowerInvariant(), "test_second");
            Assert.That(program.Keys.Line(0, number), Is.EqualTo("test_first"));
            Assert.That(program.Keys.Line(1, number), Is.EqualTo("test_second"));
            Assert.That(program.Keys.Line(2, number), Is.Empty);
            Assert.That(program.Keys.Line(0, 1), Is.Empty);
        }

        private string[] Lines(params string[] keys) => System.Array.ConvertAll(keys, program.Line);

        private void Tap(string key)
        {
            program.Keys.Press(key);
            program.Keys.Release(key);
            program.Console.Run();
        }
    }
}
