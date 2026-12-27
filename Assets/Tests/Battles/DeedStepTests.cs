using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Steps from spot to spot.</summary>
    public sealed class DeedStepTests
    {
        [Test]
        public void OneWalksToTheNextSpot()
        {
            DeedStage stage = WithRoomOnTwo();
            Step(stage, 2);

            Assert.That(stage.Vex.Spot, Is.SameAs(stage.Spot(2)));
            Assert.That(stage.Diary, Is.EqualTo(new[] { "tell 1 event_partyleave", "look at 2", "walk Vex to 2" }));

            stage.Ground.Arrive();
            Assert.That(stage.Noted("step ended"), Has.Length.EqualTo(1));
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void NobodyIsToldOfTheStepOfAnEnemy()
        {
            DeedStage stage = WithRoomOnTwo();
            stage.Gnaw.Spot = stage.Spot(2);
            stage.Vex.Spot = stage.Spot(4);
            Step(stage, 1, stage.Gnaw);

            Assert.That(stage.Noted("tell"), Is.Empty, "a rat is not of the party");
            Assert.That(stage.Noted("walk"), Is.EqualTo(new[] { "walk Gnaw to 1" }));
        }

        [TestCase(3, "a dead one lies there")]
        [TestCase(4, "no way leads there")]
        public void WithoutAWayToAFreeSpotHeStays(int spot, string why)
        {
            var stage = new DeedStage();
            stage.Nib.Member.Health = 0f;
            Step(stage, spot);

            Assert.That(stage.Vex.Spot, Is.SameAs(stage.Spot(1)), why);
            Assert.That(stage.Diary, Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void SomeWaysAreWalkedByAnEntryOfTheDialogs()
        {
            DeedStage stage = WithRoomOnTwo();
            stage.Spot(1).Ways[0] = new Way(2, "7:0100");
            Step(stage, 2);

            Assert.That(stage.Vex.Spot, Is.SameAs(stage.Spot(2)));
            Assert.That(stage.Diary, Is.EqualTo(new[] { "tell 1 event_partyleave", "run 7:0100" }));
            Assert.That(stage.Course.Numbers["g_MonsterIndex"], Is.EqualTo(stage.Vex.Body.Number));
            Assert.That(stage.Course.Numbers["g_TargetIndex"], Is.EqualTo(stage.Spot(2).Entity.Number));
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void AStepWhoseEntryIsNotThereIsOver()
        {
            DeedStage stage = WithRoomOnTwo();
            stage.Spot(1).Ways[0] = new Way(2, "7:0100");
            stage.Course.Missing.Add("7:0100");
            Step(stage, 2);

            Assert.That(stage.Noted("step ended"), Has.Length.EqualTo(1));
        }

        private static DeedStage WithRoomOnTwo()
        {
            var stage = new DeedStage();
            stage.Gnaw.Spot = stage.Spot(5);
            return stage;
        }

        private static void Step(DeedStage stage, int spot, Fighter who = null) =>
            stage.Deeds.Do(Turn.Step(who ?? stage.Vex, stage.Spot(spot)), stage.End);
    }
}
