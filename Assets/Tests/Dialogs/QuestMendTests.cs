using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mends of slips in what people do, in files with the names and numbers for which they are and with made-up
    /// contents.
    /// </summary>
    public sealed class QuestMendTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsQuests = true;
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void WhoSaysThatHeGivesSomethingGivesIt(bool isOn, int gifts)
        {
            stage.Choices.MendsQuests = isOn;
            stage.Level.Window("41:7595", Record.Body("Take it."), Record.Next("41:7517"))
                .Switch("1000:1", Command.Line("tell"));
            stage.Enter("scommons");
            stage.Run.Run("41:7517");

            Assert.That(
                stage.Taken().Count(one => one == "addnew_to_inventory PAX Flashpak" || one == "tell"),
                Is.EqualTo(2 * gifts));
        }

        [Test]
        public void WhereTheFileHasTheEntryItStays()
        {
            stage.Level.Window("41:7595", Record.Body("Take it."), Record.Next("41:7517"))
                .Switch("41:7517", Command.Line("wave"));
            stage.Enter("scommons").Do("41:7517");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "wave" }));
        }

        [TestCase(true, new string[0])]
        [TestCase(false, new[] { "addnew_to_inventory Nox Grumbleguard Helmet Size 5 1" })]
        public void OneOfTwoHelmetsIsGiven(bool isOn, string[] expected)
        {
            stage.Choices.MendsQuests = isOn;
            Command helmet = Command.Line("addnew_to_inventory \"Nox Grumbleguard Helmet Size 5\" 1");
            stage.Level.Switch("127120:2", helmet).Switch("127120:4", Command.Line("wave"), helmet);
            stage.Enter("bricksb").Do("127120:2");
            Assert.That(stage.Taken(), Is.EqualTo(expected));

            stage.Do("127120:4");
            Assert.That(stage.Taken().Length, Is.EqualTo(2));
        }

        [TestCase(1, 0)]
        [TestCase(2, 1)]
        public void WhoIsAMasterIsTaughtNothing(int level, int knows)
        {
            stage.Commands.Add("get_world_skill_level", call => call.Answer(1, level));
            stage.Level.Switch(
                "40:1601", Command.Line("is_in_inventory \"Cultural Symbology Thesis\" @cst"),
                Command.If(new Sum("@cst", "==", 1), Command.Line("greet")).Else(Command.Line("teach")));
            stage.Enter("scommons").Do("40:1601");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { knows == 1 ? "greet" : "teach" }));
        }

        [Test]
        public void AWeaponThatIsWornIsSeen()
        {
            stage.Commands.Add("is_in_inventory", call => call.Answer(1, 0));
            stage.Commands.Add("is_owned", call => call.Answer(1, call.Text(0) == "Long Spoon" ? 1 : 0));
            stage.Level
                .Switch("196397:66", Command.Line("is_in_inventory \"Long Spoon\" @weapon"), Offer("@weapon"))
                .Switch("196397:67", Command.Line("is_in_inventory \"Long Spoon\" @spoon"), Offer("@spoon"));
            stage.Enter("slounge").Do("196397:66");
            stage.Do("196397:67");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "offer" }), "only what is asked as a weapon");
        }

        [TestCase(true, "5573")]
        [TestCase(false, "5567")]
        public void SheAsksOnlyAfterSomebodyWhomTheyKnow(bool isOn, string expected)
        {
            stage.Choices.MendsQuests = isOn;
            AddQuestion();
            stage.Enter("sexmach").Do("58:5566");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "talk", expected }));
        }

        [Test]
        public void SheAsksAfterSomebodyWhoIsElsewhere()
        {
            AddQuestion();
            stage.Story.Party.Others.Add(new Member("stiletto"));
            stage.Enter("sexmach").Do("58:5566");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "talk", "5567" }));
        }

        [Test]
        public void BothWaysOutOfTheTowerEndTheWaiting()
        {
            stage.Level.Switch(
                "160093:195", Command.If(1, Command.Line("wave")), Command.Console("map slounge frommysterium"));
            stage.Enter("hephtower1");
            stage.Run.Set("hephtower1_grumpos_waiting", 1);
            stage.Do("160093:195");

            Assert.That(stage.Taken(), Is.EqualTo(new[]
            {
                "wave", "complete_quest Seek Grand Mysterium Abbotless", "> map slounge frommysterium",
            }));
            Assert.That(stage.Run.Number("hephtower1_grumpos_waiting"), Is.EqualTo(0));
            Assert.That(stage.Run.Number("FOUND_3KEYS_NOTE"), Is.EqualTo(1));
        }

        [TestCase(0, 0, false)]
        [TestCase(1, 0, true)]
        [TestCase(1, 1, false)]
        public void WhoHasWalkedToTheBridgeIsStillThere(int talked, int isBattle, bool isPut)
        {
            stage.Level.Switch(
                "92:1", Command.If("begins", Command.Set("talked_to_santa", 1)), Command.Line("begin"));
            stage.Enter("limbus");
            stage.Run.Set("talked_to_santa", talked);
            stage.Run.Set("limbus_battle_started", isBattle);
            stage.Taken();
            stage.Do("92:1");

            string[] asked = stage.Taken();
            Assert.That(asked.Any(one => one.StartsWith("AI_SetXYZ")), Is.EqualTo(isPut));
            Assert.That(asked.Last(), Is.EqualTo("begin"));
        }

        [TestCase(0, 0, "first")]
        [TestCase(1, 0, "second")]
        [TestCase(1, 1, "third")]
        public void TheBurgomasterAsksForWhatIsMissing(int door, int fence, string expected)
        {
            stage.Level.Switch(
                    "87:101", Command.If(new Sum("WHITE_CLUE1_SEEN", "==", 0), Command.Goto("87:126")),
                    Command.If(new Sum("WHITE_CLUE1_SEEN", "||", "WHITE_CLUE3_SEEN"), Command.Goto("87:0127")),
                    Command.If(new Sum("WHITE_CLUE1_SEEN", "&&", "WHITE_CLUE2_SEEN"), Command.Goto("87:128")))
                .Switch("87:126", Command.Line("first"))
                .Switch("87:127", Command.Line("second"))
                .Switch("87:128", Command.Line("third"));
            stage.Enter("whitendon");
            stage.Run.Set("WHITE_CLUE1_SEEN", door);
            stage.Run.Set("WHITE_CLUE2_SEEN", fence);
            stage.Do("87:101");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { expected }));
        }

        [TestCase("whitendon", 1)]
        [TestCase("somewhere", 0)]
        public void TheLastPhotographEndsTheGoalWhateverTheOrder(string file, int ends)
        {
            stage.Level.Switch("171678:18", Command.Set("WHITE_CLUE3_SEEN", 1));
            stage.Enter(file).Do("171678:18");

            Assert.That(stage.Taken().Length, Is.EqualTo(ends));
        }

        private static Command Offer(string weapon) =>
            Command.If(new Sum(weapon, "==", 0), Command.Line("offer"));

        private void AddQuestion() => stage.Level
            .Switch("58:5566", Command.Line("talk"), Command.Goto("58:5567"))
            .Switch("58:5567", Command.Line("5567"))
            .Switch("58:5573", Command.Line("5573"));
    }
}
