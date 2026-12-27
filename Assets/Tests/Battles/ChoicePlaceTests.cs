using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The spots to which he can step.</summary>
    [TestFixture]
    public sealed class ChoicePlaceTests
    {
        private ChoiceStage stage;

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        [Test]
        public void TheFreeSpotsHaveIcons()
        {
            stage.Order(2);
            Assert.That(stage.Shown, Is.EqualTo("icon_choice_move_norm 10,363, icon_choice_move_norm 42,363"));
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.IsAiming, Is.False);
        }

        [TestCase(10, 7)]
        [TestCase(41, 7)]
        [TestCase(42, 6)]
        public void TheyStandInTheOrderOfTheWays(int x, int spot)
        {
            stage.Order(2);
            stage.Point(x, 363);
            Assert.That(stage.Aim, Is.EqualTo($"Open spot {spot}"));
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToMove, Oda"));
            Assert.That(stage.Viewed, Does.EndWith($"at {spot}"));
            Assert.That(stage.Shown, Does.Contain("icon_choice_move_lite"));
            stage.Click(x, 363);
            Assert.That(stage.Asked, Is.EqualTo($"for Oda, Move Oda {spot}"));
            Assert.That(stage.Heard, Is.EqualTo("select, select, select"));
            Assert.That(stage.Battle.AimedSpot, Is.Null);
        }

        [Test]
        public void ASpotWithSomebodyDeadIsTaken()
        {
            stage.Nib.Spot = stage.Battle.SpotOf(7);
            stage.Nib.Member.Health = 0f;
            CheckOnlySix();
        }

        [Test]
        public void ASpotToWhichSomebodyIsToStepIsTaken()
        {
            stage.Battle.Waiting.Add(Turn.Use(stage.Tam, stage.Battle.SpotOf(6)));
            stage.Battle.Waiting.Add(Turn.Step(stage.Vex, stage.Battle.SpotOf(7)));
            CheckOnlySix();
        }

        [Test]
        public void ThereAreSevenAtMost()
        {
            foreach (int spot in Enumerable.Range(10, 6))
            {
                stage.Oda.Spot.Ways.Add(new Way(spot, null));
            }

            stage.Order(2);
            Assert.That(stage.Shown.Split(", ").Length, Is.EqualTo(7));
            Assert.That(stage.Shown, Does.EndWith("icon_choice_move_norm 202,363"));
        }

        [Test]
        public void ASpotToWhichTwoWaysLeadIsThereTwice()
        {
            stage.Oda.Spot.Ways.Add(new Way(7, null));
            stage.Order(2);
            Assert.That(stage.Shown.Split(", ").Length, Is.EqualTo(3));
            stage.Point(82, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 7"));
        }

        [Test]
        public void TheIconsStayAndMeanWhatIsFreeNow()
        {
            stage.Order(2);
            stage.Nib.Spot = stage.Battle.SpotOf(7);
            stage.Frame();
            Assert.That(stage.Shown.Split(", ").Length, Is.EqualTo(2));
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"));
            stage.Point(50, 370);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.EqualTo("UndefinedHotButton"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 6, at 2"));
        }

        [Test]
        public void ItsNumberAimsAtTheFirstInTheOrderOfAllSpots()
        {
            stage.Press("2");
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"));
            Assert.That(stage.Choice.Help, Is.Empty);
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 6"));
            stage.Press("8");
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"));
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectLocation"));
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open spot 7"));
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToMove, Oda"));
            stage.Press("3");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 6, at 7, at 3"));
        }

        [Test]
        public void AClickGoesToTheAimedSpotToo()
        {
            stage.Order(2);
            stage.Point(18, 370);
            stage.Press("2");
            stage.Hold(18, 370);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Move Oda 6"));
        }

        [TestCase("2 5 SPACE", "")]
        [TestCase("2 8 ENTER", ", Move Oda 6")]
        public void EnterGoesToTheAimedSpot(string keys, string turn)
        {
            stage.Press(keys);
            Assert.That(stage.Asked, Is.EqualTo("for Oda" + turn));
        }

        [TestCase("1", ", Move Oda 7")]
        [TestCase("9", "")]
        public void AfterAClickOnMoveAnEnemyHasToHaveTheNumber(string number, string turn)
        {
            stage.Press($"{number} TAB");
            stage.Course.Asked.Clear();
            stage.Order(2);
            stage.Point(18, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda" + turn));
        }

        private void CheckOnlySix()
        {
            stage.Order(2);
            Assert.That(stage.Shown, Is.EqualTo("icon_choice_move_norm 10,363"));
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"));
        }
    }
}
