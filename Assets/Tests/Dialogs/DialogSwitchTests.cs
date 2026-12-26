using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>How the commands of a switch run, one behind the other and one within the other.</summary>
    public sealed class DialogSwitchTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void CommandsRunInTheirOrder()
        {
            stage.Level.Switch(
                "1:1", Command.Set("x", 3), Command.Line("tell x"), Command.Set("x", new Sum("x", "*", "x")),
                Command.Line("tell x"));
            stage.Enter();
            stage.Commands.Add("tell", call => stage.Asked.Add($"{call.Number(0)}"));

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "3", "9" }));
        }

        [TestCase(1, "yes then on")]
        [TestCase(-1, "yes then on")]
        [TestCase(0, "no on")]
        public void AConditionRunsOneOfTwo(int number, string expected)
        {
            stage.Level.Switch(
                "1:1",
                Command.If("x", Command.Line("yes"), Command.Line("then")).Else(Command.Line("no")),
                Command.Line("on"));
            stage.Enter().Run.Set("x", number);

            stage.Do("1:1");

            Assert.That(string.Join(" ", stage.Taken()), Is.EqualTo(expected));
        }

        [Test]
        public void ALoopRunsAsLongAsItsConditionHolds()
        {
            stage.Level.Switch(
                "1:1",
                Command.Set("x", 0),
                Command.While(new Sum("x", "<", 3), Command.Line("round"), Command.Set("x", new Sum("x", "+", 1))),
                Command.Line("over"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "round", "round", "round", "over" }));
        }

        [Test]
        public void AJumpEndsTheWholeSwitch()
        {
            stage.Level
                .Switch(
                    "1:1",
                    Command.If(1, Command.If(1, Command.Goto("1:2 \\there")), Command.Line("not this")),
                    Command.Line("nor this"))
                .Switch("1:2", Command.Line("there"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "there" }));
        }

        [Test]
        public void AJumpTo0OnlyEndsIt()
        {
            stage.Level.Switch("1:1", Command.While(1, Command.Goto("0:0")), Command.Line("not this"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void GotoEndsTheSwitchAlsoWhenItsEntryIsNotThere()
        {
            stage.Level.Switch("1:1", Command.If(1, Command.Goto("1:2")), Command.Line("not this"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void AVisitComesBack()
        {
            stage.Level
                .Switch("1:1", Command.Gosub("1:$which$"), Command.Gosub("0:0"), Command.Gosub("7:7"),
                    Command.Gosub("10002"), Command.Line("back"))
                .Switch("1:2", Command.Line("there"), Command.Goto("0:0"));
            stage.Enter().Run.Set("which", 2.9);

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "there", "there", "back" }));
        }

        [Test]
        public void OnlyWhatIsThereCanRun()
        {
            stage.Level.Switch("1:1", Command.Line("one")).Window("1:2");
            stage.Enter();

            Assert.That(stage.Run.Run("1:1"), Is.True);
            Assert.That(stage.Run.Run("10001 and more"), Is.True);
            Assert.That(stage.Run.Run("1:2"), Is.True);
            Assert.That(stage.Run.Run("1:3"), Is.False);
            Assert.That(stage.Run.Run("0"), Is.False);
            Assert.That(stage.Run.Run(string.Empty), Is.False);
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "one", "one" }));
        }

        [Test]
        public void ASetNumberIsCut()
        {
            stage.Level.Switch(
                "1:1", Command.Set("third", new Sum(1, "/", 3)), Command.Set("gone", null),
                Command.Set("spaced ", 4));
            stage.Enter().Run.Set("gone", 5);
            stage.Run.Set("fine", 1.0 / 3.0);

            stage.Do("1:1");

            Assert.That(stage.Run.Number("third"), Is.EqualTo((double)(1f / 3f)));
            Assert.That(stage.Run.Number("fine"), Is.EqualTo(1.0 / 3.0), "others can set finer numbers");
            Assert.That(stage.Run.Number("gone"), Is.EqualTo(0.0));
            Assert.That(stage.Run.Number("spaced"), Is.EqualTo(4.0));
        }

        [Test]
        public void ConditionsReadWhatIsInTheWholeNumber()
        {
            stage.Level.Switch("1:1", Command.If(new Sum("x", "==", "y"), Command.Line("same")));
            stage.Enter().Run.Set("x", 1.0 / 3.0);
            stage.Run.Set("y", (double)(1f / 3f));

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void TargetsAndScenesAreCommandsOfTheirName()
        {
            stage.Level.Switch(
                "1:1", Command.Target("far door"), Command.Target("who$"), Command.PathTarget("corner"),
                Command.Scene("a_scene"));
            stage.Enter().Run.Set("who$", "the bridge");
            stage.Commands.Add("target", call => stage.Asked.Add($"target {call.Count} {call.Text(0)}"));

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[]
            {
                "target 1 far door", "target 1 the bridge", "pathtarget corner", "playscene a_scene",
            }));
        }

        [Test]
        public void KindsThatNothingComesOfAreSteppedOver()
        {
            stage.Level.Switch("1:1", Command.Of(0, null), Command.Of(7, "hello"), Command.Line("on"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "on" }));
        }

        [Test]
        public void AnEntryCanRunWhileOneRuns()
        {
            stage.Level
                .Switch("1:1", Command.Line("ask"), Command.Line("after"))
                .Switch("1:2", Command.Line("within"));
            stage.Enter();
            stage.Commands.Add("ask", call => stage.Do("1:2"));

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "within", "after" }));
        }

        [Test, Timeout(10000)]
        public void AnEndlessLoopEnds()
        {
            stage.Level
                .Switch("1:1", Command.While(1, Command.Set("x", new Sum("x", "+", 1))))
                .Switch("1:2", Command.Set("y", new Sum("y", "+", 1)), Command.Gosub("1:2"))
                .Switch("1:3", Command.Line("again"));
            stage.Enter().Do("1:1");
            stage.Frame();
            stage.Do("1:2");
            stage.Frame();
            stage.Do("1:3");

            Assert.That(stage.Run.Number("x"), Is.InRange(1000.0, 1000000.0));
            Assert.That(stage.Run.Number("y"), Is.InRange(25.0, 1000000.0));
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "again" }), "the next frame begins anew");
        }

        [Test]
        public void AFewRoundsOfJumpsAreNoEndlessLoop()
        {
            stage.Level.Switch(
                "1:1", Command.Set("x", new Sum("x", "+", 1)), Command.If(new Sum("x", "<", 15), Command.Goto("1:1")),
                Command.Line("over"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Run.Number("x"), Is.EqualTo(15.0));
            Assert.That(stage.Taken().Single(), Is.EqualTo("over"));
        }
    }
}
