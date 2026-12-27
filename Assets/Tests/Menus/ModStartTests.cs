using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Menus;

namespace Overdue.Tests
{
    /// <summary>What comes of a row that the player chooses or starts.</summary>
    [TestFixture]
    public sealed class ModStartTests
    {
        private const string MOVE = "sound movesel3.wav", OKAY = "sound okay.wav";

        private ModStage stage;

        [SetUp]
        public void SetUp() => stage = new ModStage().Fill().Open();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [TestCase("games")]
        [TestCase("scenes")]
        public void AChosenRowIsHeard(string list)
        {
            stage.Choose(list, 0);

            Assert.That(stage.Taken(), Is.EqualTo(MOVE));
        }

        [Test]
        public void OutsideAGameASceneBeginsWithoutAQuestion()
        {
            stage.Start("scenes", 1);
            Assert.That(stage.Taken(), Is.EqualTo(OKAY + "; close"));

            stage.Desk.BeGone();
            Assert.That(stage.Taken(), Is.EqualTo("watch 12"), "only when the menu is gone");
        }

        [Test]
        public void OutsideAGameASmallGameBeginsWithoutAQuestion()
        {
            stage.Start("games", 1);
            Assert.That(stage.Taken(), Is.EqualTo(OKAY + "; close"));

            stage.Desk.BeGone();
            Assert.That(stage.Taken(), Is.EqualTo("line loadape dicegame; line invoke 60:2"));
        }

        [TestCase(SaveHindrance.None)]
        [TestCase(SaveHindrance.LeaderHeld)]
        [TestCase(SaveHindrance.WrongPlace)]
        public void WhoPlaysAGameIsAskedFirst(SaveHindrance whyNotSave)
        {
            stage.Desk.WhyNotSave = whyNotSave;

            stage.Start("scenes", 0);
            Assert.That(stage.Taken(), Is.EqualTo(OKAY + "; ask AbortGameWarning"));
            stage.Desk.Question.Answers[0].Chosen();
            Assert.That(stage.Taken(), Is.EqualTo("close"));
            stage.Desk.BeGone();
            Assert.That(stage.Taken(), Is.EqualTo("watch 7"));

            stage.Start("games", 0);
            Assert.That(stage.Taken(), Is.EqualTo(OKAY + "; ask PlayArcadeGameWarning"));
            stage.Desk.Question.Answers[0].Chosen();
            Assert.That(stage.Taken(), Is.EqualTo("close"));
            stage.Desk.BeGone();
            Assert.That(stage.Taken(), Is.EqualTo("line loadape ball; line invoke 50:1"));
        }

        [TestCase("games")]
        [TestCase("scenes")]
        public void WithNoNothingHappens(string list)
        {
            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.Start(list, 0);
            stage.Asked.Clear();

            stage.Desk.Question.Answers[1].Chosen?.Invoke();

            Assert.That(stage.Taken(), Is.Empty);
        }

        [TestCase("games")]
        [TestCase("scenes")]
        public void NobodyIsAskedWhenTheGameWasSavedInThisMenu(string list)
        {
            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.Desk.HasSaved = true;

            stage.Start(list, 0);

            Assert.That(stage.Taken(), Is.EqualTo(OKAY + "; close"));
        }

        [TestCase("games", "PlayArcadeGame | PlayArcadeGameWarning | PlayArcadeGameQuestion", "PlayArcadeGameYesHelp")]
        [TestCase("scenes", "ViewCinematic | AbortGameWarning | ViewCinematicQuestion", "ViewCinematicYesHelp")]
        public void TheQuestionsHaveTheirTexts(string list, string question, string helpOfYes)
        {
            stage.Desk.WhyNotSave = SaveHindrance.None;

            stage.Start(list, 0);

            Question asked = stage.Desk.Question;
            Assert.That($"{asked.Title} | {asked.Text} | {asked.Help}", Is.EqualTo(question));
            Assert.That(
                asked.Answers.Select(answer => $"{answer.Name}: {answer.Help}"),
                Is.EqualTo(new[] { $"Yes: {helpOfYes}", "No: KeepPlayingTheCurrentGame" }));
        }

        [Test]
        public void HeComesBackToThePageFromAGameThatItBegan()
        {
            stage.Start("games", 0);
            stage.Desk.BeGone();
            stage.Asked.Clear();

            stage.Tell("ape_arcade_returnfromgame");
            Assert.That(stage.Taken(), Is.EqualTo("line mainmenu mods"));

            stage.Tell("ape_arcade_returnfromgame");
            Assert.That(stage.Taken(), Is.Empty, "the next one was played at a machine");
        }

        [Test]
        public void HeComesBackAlsoWhenAnotherGameWasRegisteredSince()
        {
            stage.Start("games", 0);
            stage.Desk.BeGone();
            stage.Register("Pinball", "pinball", "50:1");
            stage.Asked.Clear();

            stage.Tell("APE_ARCADE_ReturnFromGame");

            Assert.That(stage.Taken(), Is.EqualTo("line mainmenu mods"));
        }

        [Test]
        public void FromAGameAtAMachineHeGoesNowhere()
        {
            stage.Tell("APE_ARCADE_ReturnFromGame");
            Assert.That(stage.Taken(), Is.Empty);

            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.Start("games", 0);
            stage.Desk.Question.Answers[1].Chosen?.Invoke();
            stage.Asked.Clear();
            stage.Tell("APE_ARCADE_ReturnFromGame");
            Assert.That(stage.Taken(), Is.Empty, "he said no on the page");
        }
    }
}
