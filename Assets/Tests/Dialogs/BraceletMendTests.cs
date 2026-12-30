using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mend that lets the party give a bracelet back, in a file with the name and the numbers for which it is and
    /// with made-up words.
    /// </summary>
    public sealed class BraceletMendTests
    {
        private const string HER_TALK = "5:0601", WHETHER = "5:0470", NEWS = "5:0420", ON_HER_WAY = "5:0425";
        private const int GIVES_BACK = 0, KEEPS = 1;

        private DialogStage stage;
        private int carried;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsBracelet = true;
            carried = 1;
            stage.Commands.Add("is_in_inventory", call =>
                call.Answer(1, call.Text(0) == "Valesta's Bracelet" ? carried : 0));
        }

        [TestCase(true, 1, WHETHER)]
        [TestCase(true, 0, NEWS)]
        [TestCase(false, 1, NEWS)]
        public void SheIsAskedOnlyByWhoCarriesIt(bool isOn, int count, string expected)
        {
            stage.Choices.MendsBracelet = isOn;
            carried = count;
            Meet();

            Assert.That(stage.Open, Is.EqualTo(new[] { DialogFile.Number(expected) }));
        }

        [Test]
        public void WhoGivesItBackGetsThePrizeAndThenHearsWhatSheHasToSay()
        {
            Meet();
            stage.Run.Choose(DialogFile.Number(WHETHER), GIVES_BACK);

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "prize" }));
            Assert.That(stage.Open, Is.EqualTo(new[] { DialogFile.Number(NEWS) }));
        }

        [Test]
        public void WhoKeepsItHearsWhatSheHasToSay()
        {
            Meet();
            stage.Run.Choose(DialogFile.Number(WHETHER), KEEPS);

            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Open, Is.EqualTo(new[] { DialogFile.Number(NEWS) }));
        }

        [Test]
        public void OnHerWaySheIsNotHeldUp()
        {
            Meet(isOnHerWay: true);

            Assert.That(stage.Open, Is.EqualTo(new[] { DialogFile.Number(ON_HER_WAY) }));
        }

        // Nobody has the bracelet so early in the game, but our own menu can give it.
        [TestCase(GIVES_BACK, "prize")]
        [TestCase(KEEPS, "before")]
        public void BeforeTheDoorIsOpenHerTalkIsAsItWas(int choice, string expected)
        {
            Enter("rowdys");
            stage.Do(WHETHER);
            stage.Run.Choose(DialogFile.Number(WHETHER), choice);

            Assert.That(stage.Taken(), Is.EqualTo(new[] { expected }));
            Assert.That(stage.Open, Is.Empty);
        }

        [Test]
        public void AnotherFileStays()
        {
            Enter("somewhere");
            stage.Run.Set("met_deanamo_v", 1);
            stage.Do(HER_TALK);

            Assert.That(stage.Open, Is.EqualTo(new[] { DialogFile.Number(NEWS) }));
        }

        // The door is open, and she has not asked yet.
        private void Meet(bool isOnHerWay = false)
        {
            Enter("rowdys");
            stage.Run.Set("met_deanamo_v", 1);
            stage.Run.Set("valesta_on_route", isOnHerWay ? 1 : 0);
            stage.Do(HER_TALK);
        }

        private void Enter(string file)
        {
            stage.Level
                .Window(NEWS, Record.Body("Where is she?"))
                .Window(ON_HER_WAY, Record.Body("Wait!"))
                .Window(WHETHER, Record.Choice("Give it", "5:0474"), Record.Choice("Keep it", "5:0402"))
                .Switch("5:0402", Command.Line("before"))
                .Switch("5:0474", Command.Line("prize"), Command.Goto("0:0"))
                .Switch(
                    HER_TALK, Command.If(new Sum("valesta_on_route", "==", 1), Command.Goto(ON_HER_WAY)),
                    Command.Goto(NEWS));
            stage.Enter(file);
            stage.Taken();
        }
    }
}
