using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What the net of ways gets to know of a step that is being chosen.</summary>
    [TestFixture]
    public sealed class ChoiceStepTests
    {
        private ChoiceStage stage;

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        private string Told => $"{stage.Battle.IsStepping} {stage.Battle.StepClicks}";

        [Test]
        public void EachClickOnTheCommandIsCounted()
        {
            Assert.That(Told, Is.EqualTo("False 0"));
            stage.Order(2);
            Assert.That(Told, Is.EqualTo("True 1"));
            stage.Press("MOUSE2");
            stage.Frame();
            Assert.That(Told, Is.EqualTo("False 1"));
            stage.Order(2);
            Assert.That(Told, Is.EqualTo("True 2"));
        }

        [Test]
        public void ItsNumberIsNotCounted()
        {
            stage.Press("2");
            stage.Frame();
            Assert.That(Told, Is.EqualTo("True 0"));
        }

        [Test]
        public void WhenTheSpotIsChosenItIsOver()
        {
            stage.Order(2);
            stage.Click(18, 370);
            stage.Frame();
            Assert.That(Told, Is.EqualTo("False 1"));
        }

        [Test]
        public void WhenItBeginsAnewNothingIsCountedYet()
        {
            stage.Order(2);
            stage.EndAndBegin();
            Assert.That(Told, Is.EqualTo("False 0"));
        }
    }
}
