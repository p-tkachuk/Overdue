using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mends of goals that never come or never go, in files with the names and numbers for which they are and with
    /// made-up contents.
    /// </summary>
    public sealed class GoalMendTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsGoals = true;
        }

        [TestCase(true, new[] { "add_quest Find Detta", "add_quest Retrieve Keystone" })]
        [TestCase(false, new[] { "add_quest Retrieve Keystone" })]
        public void TheGoalOfTheFourPartsIsGiven(bool isOn, string[] expected)
        {
            stage.Choices.MendsGoals = isOn;
            stage.Level.Switch("125169:3", Command.Line("add_quest \"Retrieve Keystone\""));
            stage.Enter("onegate").Do("125169:3");

            Assert.That(stage.Taken(), Is.EqualTo(expected));
        }

        [Test]
        public void APlaceThatWasFoundBeforeIsNoGoal()
        {
            stage.Level.Switch(
                "192560:3", Command.Line("add_quest \"Find Pillars\""), Command.Line("add_quest \"Find Bridge\""));
            stage.Enter("limbus");
            stage.Run.Set("foundbridge", 1);
            stage.Do("192560:3");

            Assert.That(stage.Taken(), Is.EqualTo(new[]
            {
                "add_quest Find Pillars", "add_quest Find Bridge", "complete_quest Find Bridge",
            }));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void NobodyIsToHearOfWhomHeHasMet(int hasMet, int given)
        {
            stage.Level.Switch("127122:30", Command.Line("add_quest \"Know about Conrad\""));
            stage.Enter("bricksd");
            stage.Run.Set("MET_CONRAD", hasMet);
            stage.Do("127122:30");

            Assert.That(stage.Taken().Length, Is.EqualTo(given));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(2, 1)]
        public void WhoTalksToHimHasTalkedToHim(int quest, int ended)
        {
            stage.Level.Switch(
                "104525:38", Command.If(
                    new Sum("@knowConrad", "==", 2), Command.Line("complete_quest \"Talk to Conrad\"")));
            stage.Enter("tenements");
            stage.Run.Set("@knowConrad", quest);
            stage.Do("104525:38");

            Assert.That(stage.Taken().Length, Is.EqualTo(ended));
        }

        [Test]
        public void AVoteThatIsKnownIsNotAskedFor()
        {
            stage.Level
                .Switch("63:1", Command.Line("complete_quest \"What is Proposition 3 Vote\""))
                .Switch("63:2", Command.Line("add_quest \"Need To Know All Council Votes\""));
            stage.Enter("votowne").Do("63:1");
            stage.Taken();
            stage.Do("63:2");

            Assert.That(stage.Taken(), Is.EqualTo(new[]
            {
                "add_quest Need To Know All Council Votes", "complete_quest What is Proposition 3 Vote",
            }));
        }
    }
}
