using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>The commands that this part carries out itself: those of dialogs, and those of the console.</summary>
    public sealed class DialogCommandTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void ElementsAreAssigned()
        {
            Say("assign Q[3] 5 x -1.5", "assign Q[255] 7 8", "assign B[0] 1", "deassign B[0] 0");

            Assert.That(stage.Story.Variables.Array('Q').Skip(2).Take(4), Is.EqualTo(new[] { 0f, 5f, 4f, -1.5f }));
            Assert.That(stage.Story.Variables.Array('Q')[255], Is.EqualTo(7f));
            Assert.That(stage.Story.Variables.Array('B')[0], Is.EqualTo(0f));
        }

        [TestCase("deassign Q[1] 2", "1 0 0 1")]
        [TestCase("deassign Q[2] x", "1 1 0 0")]
        [TestCase("deassign Q[2] 1", "1 1 1 1")]
        [TestCase("deassign Q[1] 256", "1 1 1 1")]
        [TestCase("deassign Q[1]", "1 1 1 1")]
        public void ElementsAreTakenAway(string line, string expected)
        {
            Say("assign Q[0] 1 1 1 1", line);

            Assert.That(string.Join(" ", stage.Story.Variables.Array('Q').Take(4)), Is.EqualTo(expected));
        }

        [Test]
        public void ANumberIsSetByANameInAText()
        {
            Say("setvar_flexible which$ x", "setvar_flexible \"M[2]\" 9");

            Assert.That(stage.Run.Number("apples"), Is.EqualTo(4.0));
            Assert.That(stage.Run.Number("M[2]"), Is.EqualTo(9.0));
        }

        [Test]
        public void TheLengthOfATextIsAnswered()
        {
            Say("string_length which$ @long", "string_length nobody$ x");

            Assert.That(stage.Run.Number("@long"), Is.EqualTo(6.0));
            Assert.That(stage.Run.Number("x"), Is.EqualTo(4.0), "an empty one answers nothing");
        }

        [Test]
        public void ATextIsPutTogether()
        {
            Say("sprintf told$ \"%d %s, 100%%\" x which$", "makesequence 11.5 x where$");

            Assert.That(stage.Run.Text("told$"), Is.EqualTo("4 apples, 100%"));
            Assert.That(stage.Run.Text("where$"), Is.EqualTo("12:4"));
        }

        [Test]
        public void AListKeepsTextsWithNumbers()
        {
            Say("stab_create a", "stab_create b", "stab_append a which$ 11 @p", "stab_append a \"two words\" 12 @q",
                "stab_append b other", "stab_getsize a @size", "stab_getelem a 1 t$ @n", "stab_getelem b 0 u$ @m",
                "stab_getelem a 2 t$ @n");

            Assert.That(Numbers("a", "b", "@p", "@q", "@size", "@n", "@m"), Is.EqualTo("1 2 0 1 2 12 0"));
            Assert.That(stage.Run.Text("t$") + ", " + stage.Run.Text("u$"), Is.EqualTo("two words, other"));
        }

        [TestCase(0.4, "one")]
        [TestCase(0.5, "two")]
        [TestCase(1.49, "two")]
        [TestCase(1.6, "three")]
        [TestCase(-0.5, "one")]
        [TestCase(-0.6, "nothing")]
        [TestCase(2.5, "nothing")]
        public void ThePlaceInAListIsTheNearestWholeNumber(double place, string expected)
        {
            stage.Enter().Run.Set("place", place);
            stage.Run.Set("t$", "nothing");
            Say("stab_create a", "stab_append a \"one\"", "stab_append a \"two\"", "stab_append a \"three\"",
                "stab_getelem a place t$");

            Assert.That(stage.Run.Text("t$"), Is.EqualTo(expected));
        }

        [Test]
        public void TheNumberOfAListIsTheNearestWholeNumberToo()
        {
            stage.Enter().Run.Set("near", 1.5);
            Say("stab_create a", "stab_create b", "stab_append near which$", "stab_getsize a @a", "stab_getsize b @b",
                "stab_getsize near @near", "stab_getelem near 0 t$", "stab_destroy near", "stab_create c");

            Assert.That(Numbers("@a", "@b", "@near", "c"), Is.EqualTo("0 1 1 2"));
            Assert.That(stage.Run.Text("t$"), Is.EqualTo("apples"));
        }

        [Test]
        public void TheNumberOfAListIsGivenAgain()
        {
            Say("stab_create a", "stab_create b", "stab_append a which$ 1", "stab_destroy a", "stab_create c",
                "stab_getsize c @size", "stab_create d");

            Assert.That(Numbers("a", "b", "c", "d", "@size"), Is.EqualTo("1 2 1 3 0"));
        }

        [Test]
        public void ListsLastFromLevelToLevel()
        {
            stage.Add("gameflow/elsewhere.ape", new DialogFile().Switch("2:1", Command.Line("stab_getsize a @size")));
            Say("stab_create a", "stab_append a which$ 1");

            stage.Run.Leave();
            stage.Run.Enter("elsewhere");
            stage.Do("2:1");

            Assert.That(stage.Run.Number("@size"), Is.EqualTo(1.0));
        }

        [Test]
        public void WithTooFewArgumentsNothingHappens()
        {
            Assert.DoesNotThrow(() => Say(
                "assign", "assign Q[999] 1", "assign x 1", "deassign", "setvar_flexible", "setvar_flexible which$",
                "string_length", "string_length which$", "sprintf", "sprintf t$", "makesequence 1 2", "stab_create",
                "stab_destroy", "stab_destroy 99", "stab_append", "stab_append 99 which$ 1", "stab_getsize",
                "stab_getsize 99 x", "stab_getelem", "stab_getelem 99 0 t$"));

            Assert.That(stage.Run.Number("x"), Is.EqualTo(4.0));
        }

        [Test]
        public void TheConsoleRunsAnEntry()
        {
            stage.Level.Switch("1:2", Command.Line("ran")).Switch("0:1", Command.Line("one"));
            stage.Enter();

            foreach (string entry in new[] { "1:2", "10002", "0:1", "0", "-1", "9:9" })
            {
                stage.ConsoleCommands.Say("invoke", entry);
            }

            stage.ConsoleCommands.Say("invoke");
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "ran", "ran", "one" }));
        }

        [Test]
        public void TheConsoleSetsVariables()
        {
            stage.Enter().Run.Set("x", 4);

            stage.ConsoleCommands.Say("gamevar", "a", "2.5");
            stage.ConsoleCommands.Say("apevar", "b", "x");
            stage.ConsoleCommands.Say("gamevar", "M[3]", "6");
            stage.ConsoleCommands.Say("gamevar", "t$", "two words");
            stage.ConsoleCommands.Say("gamevar", "x");

            Assert.That(Numbers("a", "b", "M[3]", "x"), Is.EqualTo("2.5 4 6 4"));
            Assert.That(stage.Run.Text("t$"), Is.EqualTo("two words"));
        }

        [Test]
        public void TheConsoleClosesWindows()
        {
            stage.Level.Window("1:1").Window("1:2").Window("1:3");
            stage.Enter().Do("1:1");
            stage.Do("1:2");
            stage.Do("1:3");

            stage.ConsoleCommands.Say("ui_closewindow", "1:2");
            stage.ConsoleCommands.Say("ui_closewindow", "0");
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001, 10003 }));

            stage.ConsoleCommands.Say("ui_closeallwindows");
            Assert.That(stage.Open, Is.Empty);
        }

        [TestCase("loadape")]
        [TestCase("loadflo")]
        public void TheConsoleReadsAFile(string command)
        {
            stage.Add("gameflow/more.ape", new DialogFile()
                .Switch("3:1", Command.Line("one")).Switch("3:2", Command.Line("two")));
            stage.Enter();

            stage.ConsoleCommands.Say(command, "more", "3:2");
            stage.ConsoleCommands.Say(command, "more");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "two" }));
            Assert.That(stage.Run.Run("3:1"), Is.True);
        }

        [Test]
        public void BeforeAStoryNothingHappens()
        {
            Assert.DoesNotThrow(() =>
            {
                stage.ConsoleCommands.Say("invoke", "1:1");
                stage.ConsoleCommands.Say("gamevar", "x", "1");
                stage.ConsoleCommands.Say("ui_closeallwindows");
            });
        }

        private void Say(params string[] lines)
        {
            stage.Level.Switch("1:1", lines.Select(Command.Line).ToArray());
            stage.Enter().Run.Set("x", 4);
            stage.Run.Set("which$", "apples");
            stage.Do("1:1");
        }

        private string Numbers(params string[] names) =>
            string.Join(" ", names.Select(name =>
                stage.Run.Number(name).ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }
}
