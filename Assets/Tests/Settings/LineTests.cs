using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Asking;

namespace Overdue.Tests
{
    /// <summary>Lines of the console: spec.md, 2.</summary>
    public sealed class LineTests
    {
        private MadeUpProgram program;

        [SetUp]
        public void Begin() => program = new MadeUpProgram().Begin();

        [TearDown]
        public void End() => program.Dispose();

        private List<string> Carried => program.Commands.Carried;

        [Test]
        public void LinesWaitForTheNextRunAndKeepTheirOrder()
        {
            program.Console.Add("test_a");
            program.Console.Add("test_b");
            Assert.That(Carried, Is.Empty);

            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b" }));

            program.Console.Run();
            Assert.That(Carried, Has.Count.EqualTo(2));
        }

        [TestCase("test_a;test_b")]
        [TestCase("test_a ; test_b ;")]
        [TestCase("test_a\ntest_b")]
        [TestCase("test_a\r\n\r\ntest_b\r\n")]
        [TestCase(";;test_a\n;\ntest_b")]
        public void ALineEndsAtASemicolonAndAtTheEndOfTheText(string lines)
        {
            program.Run(lines);
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b" }));
        }

        [TestCase("test one two", "test|one|two")]
        [TestCase("  test\tone  \t two ", "test|one|two")]
        [TestCase("test \"one two\" three", "test|one two|three")]
        [TestCase("test \"one; two\"; test_b", "test|one; two")]
        [TestCase("test \"\" two", "test||two")]
        [TestCase("\"test\" one", "test|one")]
        [TestCase("test one // two", "test|one")]
        [TestCase("test one //two", "test|one")]
        [TestCase("test \"one // two\"", "test|one // two")]
        [TestCase("test 8 *", "test|8|*")]
        [TestCase("test a/b 5:12 -1 @x$", "test|a/b|5:12|-1|@x$")]
        public void ALineIsMadeOfWords(string line, string call)
        {
            program.Run(line);
            Assert.That(Carried[0], Is.EqualTo(call));
        }

        [Test]
        public void ARemarkEndsWithItsLineOfText()
        {
            program.Run("// test_a\r\ntest_b // and so on\r\ntest_c");
            Assert.That(Carried, Is.EqualTo(new[] { "test_b", "test_c" }));
        }

        [Test]
        public void AnotherPartsCommandGetsNumbersToo()
        {
            var numbers = new List<double>();
            int count = 0;
            program.Commands.Seen = call =>
            {
                count = call.Count;
                numbers.AddRange(Enumerable.Range(0, 5).Select(call.Number));
                Assert.That(call.Text(4), Is.Empty);
            };
            program.Run("test -0.5 .25 8 word");

            Assert.That(count, Is.EqualTo(4));
            Assert.That(numbers, Is.EqualTo(new[] { -0.5, 0.25, 8.0, 0.0, 0.0 }));
        }

        [Test]
        public void AnotherPartsCommandCanAnswerIntoAVariable()
        {
            program.Commands.Seen = call => call.Answer(1, 12.0);
            program.Run("test one answer");
            Assert.That(program.Settings.Text("answer"), Is.EqualTo("12"));
        }

        [TestCase("test one \"two three\"  four ", "one \"two three\"  four")]
        [TestCase("  test   \"one\"; test_b two", "\"one\"")]
        [TestCase("\"test\" one\t two // three", "one\t two")]
        [TestCase("test", "")]
        [TestCase("alias other \"test one  two\"; other", "one  two")]
        public void AnotherPartsCommandGetsWhatStandsBehindItsNameAsItIsWritten(string line, string rest)
        {
            var seen = new List<string>();
            program.Commands.Seen = call =>
            {
                if (call.Name == "test")
                {
                    seen.Add(call.Rest);
                }
            };
            program.Run(line);

            Assert.That(seen, Is.EqualTo(new[] { rest }));
        }

        [Test]
        public void AWordOfAnotherPartsCommandIsItsArgument()
        {
            var words = new List<string>();
            program.Commands.Seen = call => words.AddRange(Enumerable.Range(0, 3).Select(call.Word));
            program.Run("test one \"two three\"");

            Assert.That(words, Is.EqualTo(new[] { "one", "two three", string.Empty }));
        }

        [Test]
        public void AnotherPartsCommandCanAnswerWithAText()
        {
            program.Commands.Seen = call =>
            {
                call.Answer(1, "two  words");
                call.Answer(2, "nowhere");
            };
            program.Run("test one answer");

            Assert.That(program.Settings.Text("answer"), Is.EqualTo("two  words"));
        }

        [Test]
        public void ALineThatACommandAddsIsStillCarriedOutInTheSameRun()
        {
            program.Commands.Seen = call =>
            {
                if (call.Name == "test_a")
                {
                    program.Console.Add("test_c");
                }
            };
            program.Run("test_a; test_b");
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b", "test_c" }));
        }

        [Test]
        public void AnotherPartsCommandWinsOverAnAliasAndAVariable()
        {
            program.Settings.Add("test_lamp", "1");
            program.Run("alias test_door lamp; test_door 2; test_lamp 3");
            Assert.That(Carried, Is.EqualTo(new[] { "test_door|2", "test_lamp|3" }));
            Assert.That(program.Settings.Text("test_lamp"), Is.EqualTo("1"));
        }

        [Test]
        public void ACommandThatThrowsIsALineInTheLogAndTheNextLineFollows()
        {
            program.Commands.Add("break", call => throw new InvalidOperationException("made-up trouble"));
            program.Run("test_a; break; test_b\ntest_c");
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b", "test_c" }));
            Assert.That(program.Log, Has.Count.EqualTo(1));
        }

        [Test]
        public void ANameThatNobodyKnowsIsAskedOfTheOthersAndTheNextLineFollows()
        {
            program.Run("nobodys 1 2\ntest_b");
            Assert.That(program.Commands.Unknown, Is.EqualTo(new[] { "nobodys" }));
            Assert.That(Carried, Is.EqualTo(new[] { "test_b" }));
        }

        [Test]
        public void AnEchoGoesToTheLog()
        {
            program.Run("echo a   word \"or two\"");
            Assert.That(program.Log, Is.EqualTo(new[] { "a word or two" }));
        }

        [TestCase("test_a; leave; test_b\ntest_c")]
        [TestCase("alias go \"test_a; leave; test_b\"; go; test_c")]
        [TestCase("exec leaving; test_c")]
        public void ACommandCanHoldBackWhatIsBehindItUntilTheNextRun(string lines)
        {
            program.Files.Write("configs/leaving.cfg", "test_a\nleave\ntest_b");
            program.Commands.Add("leave", call =>
            {
                program.Console.Add("test_d");
                program.Console.Wait();
            });
            program.Run(lines);
            Assert.That(Carried, Is.EqualTo(new[] { "test_a" }));

            program.Console.Add("test_e");
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b", "test_c", "test_d", "test_e" }));
        }

        [Test]
        public void EachOfTwoCommandsHoldsBackWhatIsBehindIt()
        {
            program.Commands.Add("leave", call => program.Console.Wait());
            program.Run("leave; test_a; leave; test_b");
            Assert.That(Carried, Is.Empty);
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_a" }));
            program.Console.Run();
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b" }));
        }

        [Test]
        public void AnAliasIsALineBeforeTheOthers()
        {
            program.Run("alias both \"test_a 1; test_b\"\nBoth and more; test_c");
            Assert.That(Carried, Is.EqualTo(new[] { "test_a|1", "test_b", "test_c" }));
        }

        [Test]
        public void AnAliasCanBeWrittenWithoutMarks()
        {
            program.Run("alias say test   one \"two  three\"\nsay");
            Assert.That(Carried, Is.EqualTo(new[] { "test|one|two|three" }));
        }

        [Test]
        public void AnAliasCanTakeTurns()
        {
            program.Run("alias light light_on");
            program.Run("alias light_on \"test_lamp 1; alias light light_off\"");
            program.Run("alias light_off \"test_lamp 0; alias light light_on\"");
            program.Run("light; light; light");
            Assert.That(Carried, Is.EqualTo(new[] { "test_lamp|1", "test_lamp|0", "test_lamp|1" }));
        }

        [Test]
        public void TenAliasesInOneRunAreNotTooMany()
        {
            program.Run("alias say test_a");
            program.Run(string.Concat(Enumerable.Repeat("say; ", 10)));
            Assert.That(Carried, Has.Count.EqualTo(10));
        }

        [Test]
        public void AliasesInACircleAreBrokenOffAndTheLinesBehindThemFollow()
        {
            program.Run("alias here there\nalias there here\nhere; test_b");
            Assert.That(program.Log, Is.Not.Empty);
            Assert.That(Carried, Is.EqualTo(new[] { "test_b" }));

            program.Run("alias say test_c; say");
            Assert.That(Carried, Is.EqualTo(new[] { "test_b", "test_c" }));
        }

        [TestCase("exec lamps.cfg")]
        [TestCase("exec lamps")]
        [TestCase("EXEC Lamps")]
        public void AFileIsCarriedOutBeforeTheOtherLines(string line)
        {
            program.Files.Write("configs/lamps.cfg", "// lamps\r\ntest_a 1\r\n\r\ntest_b \"x y\" // on\r\n");
            program.Run(line + "; test_c");
            Assert.That(Carried, Is.EqualTo(new[] { "test_a|1", "test_b|x y", "test_c" }));
        }

        [Test]
        public void AFileCanCarryOutAnother()
        {
            program.Files.Write("configs/one.cfg", "test_a\nexec two.cfg\ntest_c");
            program.Files.Write("configs/two.cfg", "test_b");
            program.Run("exec one");
            Assert.That(Carried, Is.EqualTo(new[] { "test_a", "test_b", "test_c" }));
        }

        [Test]
        public void AFileThatIsNotThereIsOnlyALineInTheLog()
        {
            program.Run("exec nothing.cfg; test_b");
            Assert.That(program.Log, Has.Count.EqualTo(1));
            Assert.That(Carried, Is.EqualTo(new[] { "test_b" }));
        }

        [TestCase("set")]
        [TestCase("set one")]
        [TestCase("exec")]
        [TestCase("bind")]
        [TestCase("bind nokey test")]
        [TestCase("unbind")]
        [TestCase("popbind")]
        [TestCase("\"")]
        [TestCase("test_a \"one")]
        [TestCase("\"\"")]
        public void AWrongLineStopsNothing(string line)
        {
            program.Run(line);
            program.Run("test_b");
            Assert.That(Carried.Last(), Is.EqualTo("test_b"));
            Assert.That(program.Settings.Text("one"), Is.Empty);
        }

        [Test]
        public void ALongFileIsCarriedOutQuickly()
        {
            program.Files.Write("configs/long.cfg", string.Concat(
                Enumerable.Range(0, 5000).Select(index => $"set variable{index % 50} \"{index}\" // a remark\r\n")));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            program.Run("exec long");
            Assert.That(program.Settings.Number("variable49"), Is.EqualTo(4999f));
            Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(1)));
        }
    }
}
