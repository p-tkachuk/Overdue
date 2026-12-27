using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>Which way of several is taken, and what the next map is called (sections 3 and 4).</summary>
    public sealed class JourneyTests
    {
        [Test]
        public void TheProgramBeginsInTheBlackMap()
        {
            using var stage = new FlowStage(null);

            stage.Flow.Start();

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.MapName, Is.EqualTo("black"));
            Assert.That(journey.Start, Is.Null);
            Assert.That(journey.IsBetweenScenes, Is.False);
        }

        [TestCase("yardsgate", "yardsgate")]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void ADoorLeadsToItsStart(string start, string taken)
        {
            using var stage = new FlowStage();

            stage.Flow.Go("HALL", start);

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.MapName, Is.EqualTo("HALL"));
            Assert.That(journey.Start, Is.EqualTo(taken));
            Assert.That(journey.IsBetweenScenes, Is.False);
        }

        [Test]
        public void TheFirstWayCountsAndTheOthersAreForgotten()
        {
            using var stage = new FlowStage();
            stage.Install(FlowStage.USER + "/anoxsave3");

            stage.Flow.Go("attic", null);
            stage.Flow.Go(null, null);
            stage.Flow.Go("hall", "a");
            stage.Flow.Go("yard", "b");
            stage.Flow.Load("3");
            stage.Line("map black");

            Assert.That(stage.Flow.Take()?.Start, Is.EqualTo("a"));
            Assert.That(stage.Flow.Take(), Is.Null);
        }

        [Test]
        public void ASaveCanBeTheFirst()
        {
            using var stage = new FlowStage();
            stage.Install(FlowStage.USER + "/anoxsave3");

            stage.Flow.Load("3");
            stage.Flow.Go("yard", "b");

            Assert.That(stage.Flow.Take()?.Save, Is.Not.Null);
        }

        [Test]
        public void AWayThatIsAskedForBetweenTwoLevelsIsTakenFromTheSecond()
        {
            using var stage = new FlowStage();
            stage.Line("map hall; map yard fromhall");

            stage.Travel();

            Assert.That(stage.Flow.Take()?.Start, Is.EqualTo("fromhall"));
        }

        [Test]
        public void LeavingALevelForgetsNoWay()
        {
            using var stage = new FlowStage();
            stage.Flow.Go("hall", "a");
            stage.Flow.Take();

            stage.Flow.Go("yard", "b");
            stage.Flow.Leave();

            Assert.That(stage.Flow.Take()?.Start, Is.EqualTo("b"));
        }

        [TestCase("YARD", "900:12")]
        [TestCase("hall", "900:300")]
        [TestCase("mill", "900:14")]
        public void TheDialogsSayWhatAMapIsCalled(string mapName, string entry)
        {
            using var stage = new FlowStage();

            stage.Flow.Announce(mapName);

            Assert.That(stage.Asked.Entries, Is.EqualTo(new[] { "900:0", entry }));
        }

        [Test]
        public void ForAMapWithoutANameTheLastOneIsForgotten()
        {
            using var stage = new FlowStage();

            stage.Flow.Announce("black");

            Assert.That(stage.Asked.Entries, Is.EqualTo(new[] { "900:0" }));
        }
    }
}
