using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Our two mends of slips in the game's dialogs, which are off until they are turned on.</summary>
    public sealed class DialogMendTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Commands.Add("ask", call => call.Answer(call.Count - 1, 1));
        }

        [TestCase(true, "yes 1")]
        [TestCase(false, "0")]
        public void AnAnswerIsReadUnderItsName(bool isOn, string expected)
        {
            stage.Choices.MendsMisspeltAnswers = isOn;
            stage.Level.Switch(
                "1:1", Command.Line("ask \"a book\" @HasIt"),
                Command.If(new Sum(new Sum("hasit", "==", 1), "&&", 1), Command.SetText("told$=\"yes \"")),
                Command.SetText("many$=\"%d\"", "hasit"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Run.Text("told$") + stage.Run.Text("many$"), Is.EqualTo(expected));
        }

        [Test]
        public void AThingOfTheSameNameIsNotTheAnswer()
        {
            stage.Choices.MendsMisspeltAnswers = true;
            stage.Level.Switch(
                "1:1", Command.Line("ask \"Rations\" @rations"), Command.Line("ask \"Stones\" @stones"),
                Command.If("rations", Command.Line("eat")), Command.If("stones", Command.Line("throw")));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "eat", "throw" }));
        }

        [Test]
        public void ANameThatTheFileSetsStays()
        {
            stage.Choices.MendsMisspeltAnswers = true;
            stage.Level
                .Switch(
                    "1:1", Command.Line("ask @one"), Command.Line("ask @two"), Command.Line("ask @three"),
                    Command.If("one", Command.Line("first")), Command.If("two", Command.Line("second")),
                    Command.If("three", Command.Line("third")))
                .Switch("1:2", Command.Set("ONE", 0), Command.Line("other two"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "third" }));
        }

        [Test]
        public void AnotherSwitchReadsWhatItSays()
        {
            stage.Choices.MendsMisspeltAnswers = true;
            stage.Level
                .Switch("1:1", Command.Line("ask @it"), Command.Gosub("1:2"))
                .Switch("1:2", Command.If("it", Command.Line("yes")));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.Empty);
        }

        [TestCase(true, 1, "Finish Tower Tasks: shut")]
        [TestCase(true, 2, "Finish Tower Tasks: open")]
        [TestCase(false, 2, "Follow Abbot: shut")]
        public void TheDoorOfTheTowerAsksForAnotherQuest(bool isOn, int quest, string expected)
        {
            string asked = null;
            stage.Choices.MendsTowerDoor = isOn;
            stage.Commands.Add("is_quest_done", call =>
            {
                asked = call.Text(0);
                call.Answer(1, quest);
            });
            AddDoor("hephtower1", "is_quest_done \"Follow Abbot\" @fabbot");

            stage.Do("72:8701");

            Assert.That($"{asked}: {stage.Taken()[0]}", Is.EqualTo(expected));
        }

        [TestCase("hephtower2", "is_quest_done \"Follow Abbot\" @fabbot")]
        [TestCase("hephtower1", "is_quest_done \"Follow Him\" @fabbot")]
        public void OtherDoorsStay(string file, string line)
        {
            stage.Choices.MendsTowerDoor = true;
            stage.Commands.Add("is_quest_done", call => call.Answer(1, 2));
            AddDoor(file, line);

            stage.Do("72:8701");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "shut" }));
        }

        // The first two commands stand at the places 1 and 7.
        private void AddDoor(string file, string line)
        {
            stage.Add($"gameflow/{file}.ape", new DialogFile().Switch(
                "72:8701", Command.Line(line),
                Command.If(
                    new Sum(new Sum("@fabbot", "<=", 2), "&&", new Sum("@see_mysterium", "!=", 2)),
                    Command.Line("shut")).Else(Command.Line("open"))));
            stage.Begin(stage.Story);
            stage.Run.Enter(file);
        }
    }
}
