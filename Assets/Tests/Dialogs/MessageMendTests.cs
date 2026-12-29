using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mends of what the player is told: wrong messages and captions, and none where there should be one. In files
    /// with the names and numbers for which they are, with made-up contents.
    /// </summary>
    public sealed class MessageMendTests
    {
        private static readonly object[] AT_THE_LEFT = { 8, 236, 1, 1, 1, 1 };

        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsMessages = true;
            stage.Choices.TellsOfGifts = true;
            stage.Commands.Add("addnew_to_inventory", call => { });
            stage.Level.Switch("1000:1", Command.Line("tell"));
        }

        private string Told => stage.Run.Text("got_object$");

        [TestCase(1, 0)]
        [TestCase(2, 1)]
        public void ABerryIsToldOfOnlyWhenOneWasSoaked(int action, int told)
        {
            stage.Level.Switch(
                "89:1718", Command.Line("look"), Command.Set("timed_message", 99),
                Command.SetText("timed_message$=\"A berry\""), Command.Gosub("1000:1"), Command.Line("end"));
            stage.Enter("tensil");
            stage.Run.Set("@RhoWaterAction", action);
            stage.Do("89:1718");

            string[] asked = stage.Taken();
            Assert.That(asked.Count(one => one == "tell"), Is.EqualTo(told));
            Assert.That((asked.First(), asked.Last()), Is.EqualTo(("look", "end")));
        }

        [Test]
        public void EachPrizeThatWasFoundIsPutAway()
        {
            stage.Level.Switch("126914:28", PutAway("mburger_prize_found1"), PutAway("mburger_prize_found2"));
            stage.Enter("mburger");
            stage.Run.Set("mburger_prize_found2", 1);
            stage.Do("126914:28");

            Assert.That(stage.Run.Number("mburger_prize_found1"), Is.EqualTo(0));
            Assert.That(stage.Run.Number("mburger_prize_found2"), Is.EqualTo(2));
        }

        [TestCase(9, "2 Tin Cups")]
        [TestCase(5, "Spoon")]
        [TestCase(1, "Old Boot")]
        public void APrizeIsToldAsWhatItIs(int found, string expected)
        {
            Command cup = Command.Line("addnew_to_inventory \"Tin Cup\"");
            stage.Level.Window("666:223", Record.Body("All"))
                .Switch(
                    "666:225", Command.If(
                        new Sum("@Bonus", "==", 9), cup, cup, Command.SetText("@prize_desc$=\"Old Boot\"")).Else(
                        Command.If(new Sum("@Bonus", "==", 5), Command.Line("addnew_to_inventory Spoon")).Else(
                            Command.SetText("@prize_desc$=\"Old Boot\""))));
            stage.Enter("sewagic1a");
            stage.Run.Set("@Bonus", found);
            stage.Do("666:225");

            Assert.That(stage.Run.Text("@prize_desc$"), Is.EqualTo(expected));
        }

        [TestCase(0, 0)]
        [TestCase(2, 1)]
        public void NothingIsReceivedForNothing(int found, int lines)
        {
            stage.Level
                .Window("666:223", Record.Print("Received", null, AT_THE_LEFT, new Sum("@prize_given", ">", 0)))
                .Switch("666:225", Command.Line("wave"));
            stage.Enter("sewagic1a");
            stage.Run.Set("@prize_given", 1);
            stage.Run.Set("@Bonus", found);
            stage.Do("666:223");

            Assert.That(stage.Page("666:223").Prints.Count, Is.EqualTo(lines));
        }

        [Test]
        public void TheDegreeOfASkillIsShownToGrow()
        {
            stage.Level.Switch(
                "3000:11", Command.Set("world_skill_level", 2), Command.Line("playsound ui/one.wav"));
            stage.Enter("global02").Do("3000:11");

            Assert.That(stage.Run.Number("world_skill_level"), Is.EqualTo(1));
        }

        [TestCase(1, "2P-b: Cellar", TestName = "ACaptionNamesThePlaceThatIsMarked")]
        [TestCase(2, "1P-a: Kitchen", TestName = "ARightCaptionStays")]
        [TestCase(3, "2P-a: Kitchen", TestName = "AMissingCaptionIsCalledAsOthersOfItsKind")]
        public void Captions(int which, string expected)
        {
            stage.Level.Window(
                    "80:7501", Caption(1, "2M-b: Cellar"), Caption(2, "1P-a: Kitchen"))
                .Switch("80:1", Plan(1, 5, "assign E[21] 0 1 0"))
                .Switch("80:2", Plan(2, 6, "assign E[11] 1 0 0"))
                .Switch("80:3", Plan(3, 6, "assign E[21] 1 0 0"));
            stage.Enter("kraptonmaze");
            stage.Run.Set("krapton_whichcomp", which);
            stage.Do("80:7501");

            Assert.That(
                stage.Page("80:7501").Prints.Select(one => one.Text), Is.EqualTo(new[] { expected }));
        }

        [TestCase(true, "Playing Cards")]
        [TestCase(false, "")]
        public void AGiftIsToldOf(bool isOn, string expected)
        {
            stage.Choices.TellsOfGifts = isOn;
            stage.Level.Switch(
                "160723:17", Command.Line("addnew_to_inventory \"Playing Cards\""), Command.Line("go on"));
            stage.Enter("starport").Do("160723:17");

            Assert.That(Told, Is.EqualTo(expected));
            Assert.That(stage.Taken(), Is.EqualTo(isOn ? new[] { "tell", "go on" } : new[] { "go on" }));
        }

        [Test]
        public void SeveralGiftsAreToldOfAtOnce()
        {
            stage.Level.Switch(
                "160723:17", Command.Line("addnew_to_inventory Cup 3"), Command.Line("addnew_to_inventory Spoon"));
            stage.Enter("starport").Do("160723:17");

            Assert.That(Told, Is.EqualTo("3 Cups, Spoon"));
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "tell" }));
        }

        [Test]
        public void MoreOfTheSameOnAConditionIsNotToldOfAgain()
        {
            stage.Level.Switch(
                "160723:17", Command.Line("addnew_to_inventory Cup"),
                Command.If(new Sum("guests", "==", 2), Command.Line("addnew_to_inventory Cup")),
                Command.If(new Sum("guests", "==", 2), Command.Line("addnew_to_inventory Spoon")));
            stage.Enter("starport");
            stage.Run.Set("guests", 2);
            stage.Do("160723:17");

            Assert.That(Told, Is.EqualTo("Spoon"));
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "tell", "tell" }));
        }

        [Test]
        public void AGiftWithASceneIsToldOfBehindIt()
        {
            stage.Commands.Add("playscene", call => stage.Do(call.Text(2)));
            stage.Level.Switch(
                "18:101", Command.Line("addnew_to_inventory Sign"), Command.Line("playscene take_sign"));
            stage.Enter("tours").Do("18:101");

            Assert.That(Told, Is.EqualTo("Sign"));
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "tell" }));
        }

        [Test]
        public void AGiftElsewhereIsNotToldOf()
        {
            stage.Level.Switch("160723:16", Command.Line("addnew_to_inventory Cup"));
            stage.Enter("starport").Do("160723:16");

            Assert.That(stage.Taken(), Is.Empty);
        }

        private static Command PutAway(string prize) =>
            Command.If(new Sum(prize, "==", 1), Command.Set("mburger_prize_found1", 2));

        private static DialogFile.Act<System.IO.BinaryWriter> Caption(int which, string text) =>
            Record.Print(text, null, AT_THE_LEFT, new Sum("krapton_whichcomp", "==", which));

        private static Command[] Plan(int which, int kind, string marks) => new[]
        {
            Command.Set("krapton_whichcomp", which), Command.Set("current_roomtype", kind), Command.Line(marks),
        };
    }
}
