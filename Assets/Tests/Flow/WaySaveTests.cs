using System;
using System.IO;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The game saves by itself on the way into a map (section 2 of the spec).</summary>
    public sealed class WaySaveTests
    {
        // The seconds at which the clock of the stage begins, as the names of files have them.
        private const string FIRST = "save/somebody/newsave3B9ACA00.sav";

        private const string NAMED = "storysave";

        private FlowStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new FlowStage();
            stage.Story.Party.Members.Add(new Member("Tam") { Level = 7 });
            stage.Story.Party.Members.Add(new Member("Oda") { Level = 12 });
            stage.Numbers.Set("mark", 5);
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

        [TestCase("map hall")]
        [TestCase("map hall fromyard")]
        [TestCase("MAP Hall cinematic")]
        [TestCase("map hall fromyard cinematic")]
        public void AStoryThatHasANameIsSaved(string line)
        {
            stage.Settings[NAMED] = "The Yard|Behind the house";

            stage.Line(line + "; next");

            Assert.That(stage.Written(), Is.EqualTo(new[] { FIRST }));
            Assert.That(stage.Read(FIRST), Is.EqualTo(FlowSaves.FileOfStory(
                line, "The Yard|Behind the house|Party: Tam(7), Oda(12)", stage.Now, 5)));
            Assert.That(stage.Settings[NAMED], Is.Empty);
            Assert.That(stage.Console.Others, Is.Empty, "The lines behind it are still for the next level.");
            Taken(stage).IsNamed("hall");
        }

        [Test]
        public void WithoutANameTheFirstWayOnlyBeginsTheTime()
        {
            GoAfter(5000);
            GoAfter(899);
            Assert.That(stage.Written(), Is.Empty);

            stage.Travel();
            stage.Now = stage.Now.AddSeconds(1);
            stage.Line("map hall fromyard cinematic");

            string file = $"save/somebody/newsave{1000000000 + 5900:X8}.sav";
            Assert.That(stage.Written(), Is.EqualTo(new[] { file }));
            Assert.That(stage.Read(file), Is.EqualTo(FlowSaves.FileOfStory(
                "map hall fromyard cinematic",
                "auto: hall fromyard cinematic|(autosave) map hall fromyard cinematic|Party: Tam(7), Oda(12)",
                stage.Now, 5)));
        }

        [Test]
        public void EachSaveBeginsTheTimeAnew()
        {
            GoAfter(0);
            stage.Settings[NAMED] = "The Yard";
            GoAfter(600);
            GoAfter(899);
            Assert.That(stage.Written(), Has.Length.EqualTo(1));

            GoAfter(1);
            GoAfter(899);
            Assert.That(stage.Written(), Has.Length.EqualTo(2));

            GoAfter(1);
            Assert.That(stage.Written(), Has.Length.EqualTo(3));
        }

        [Test]
        public void TheBeginningOfTheProgramIsAWayToo()
        {
            using var other = new FlowStage(null);
            other.Settings[NAMED] = string.Empty;
            other.Flow.Start();
            other.Travel();
            other.Now = other.Now.AddSeconds(900);

            other.Line("map hall");

            Assert.That(other.Written(), Has.Length.EqualTo(1));
        }

        [Test]
        public void ADoorIsAWayButItsStartIsNotInTheLine()
        {
            stage.Settings[NAMED] = "The Yard";

            stage.Flow.Go("HALL", "fromyard");

            Assert.That(stage.Read(FIRST), Is.EqualTo(FlowSaves.FileOfStory(
                "map HALL", "The Yard|Party: Tam(7), Oda(12)", stage.Now, 5)));
            Assert.That(stage.Flow.Take()?.Start, Is.EqualTo("fromyard"));
        }

        [Test]
        public void ASaveInASlotDoesNotCount()
        {
            GoAfter(0);
            stage.Now = stage.Now.AddSeconds(500);
            stage.Flow.Save(1);

            GoAfter(400);

            Assert.That(stage.Written(), Has.Length.EqualTo(2));
        }

        [TestCase("loadgame 1")]
        [TestCase("loadgame newsave00000001")]
        public void ALoadBeginsTheTimeAnewAndTakesTheName(string line)
        {
            stage.Install("somebody/anoxsave1");
            stage.Files.All["save/somebody/newsave00000001.sav"] =
                FlowSaves.FileOfStory("map hall", "any", stage.Now);
            GoAfter(0);
            stage.Travel();
            stage.Settings[NAMED] = "The Yard";
            stage.Now = stage.Now.AddSeconds(5000);

            stage.Line(line);
            stage.Travel();
            Assert.That(stage.Settings[NAMED], Is.Empty);
            GoAfter(899);
            Assert.That(stage.Written(), Is.Empty);

            GoAfter(1);
            Assert.That(stage.Written(), Has.Length.EqualTo(1));
        }

        [Test]
        public void AWayThatLeadsNowhereIsNone()
        {
            stage.Settings[NAMED] = "The Yard";

            stage.Line("map attic");
            stage.Flow.Go("attic", null);

            Assert.That(stage.Written(), Is.Empty);
            Assert.That(stage.Settings[NAMED], Is.EqualTo("The Yard"));
        }

        [Test]
        public void NorIsOneThatComesTooLate()
        {
            stage.Flow.Go("yard", null);
            stage.Settings[NAMED] = "The Yard";
            stage.Now = stage.Now.AddSeconds(5000);

            stage.Line("map hall");

            Assert.That(stage.Written(), Is.Empty);
            Assert.That(stage.Settings[NAMED], Is.EqualTo("The Yard"));
        }

        [Test]
        public void NothingForbidsIt()
        {
            stage.Settings[NAMED] = "The Yard";
            stage.Numbers.Set("anox_no_save", 1);
            stage.Numbers.Set("anox_game_not_in_progress", 1);
            stage.Numbers.Set("anox_game_difficulty", 3);

            stage.Line("map hall");

            Assert.That(stage.Written(), Is.EqualTo(new[] { FIRST }));
        }

        [Test]
        public void WithoutALevelOrAUserTheNameIsGoneAndTheTimeGoesOn()
        {
            GoAfter(0);
            stage.Travel();
            stage.Settings[NAMED] = "The Yard";
            stage.Now = stage.Now.AddSeconds(900);
            stage.User = null;
            stage.Line("map hall");
            stage.Flow.Take();
            Assert.That(stage.Settings[NAMED], Is.Empty);
            Assert.That(stage.Written(), Is.Empty);
            stage.User = "zoe";
            stage.Flow.Leave();
            stage.Line("map hall");
            stage.Flow.Take();
            Assert.That(stage.Written(), Is.Empty);

            stage.Enter("yard");
            stage.Line("map hall");

            Assert.That(stage.Written(), Is.EqualTo(new[] { $"save/zoe/newsave{1000000000 + 900:X8}.sav" }));
        }

        [Test]
        public void TheNameIsGoneAfterAWayWithoutALevelOrAFile()
        {
            stage.Settings[NAMED] = "The Yard";
            // A folder has the name of the file.
            Directory.CreateDirectory(stage.Place(FIRST));
            stage.Line("map hall");
            Assert.That(stage.Settings[NAMED], Is.Empty);

            stage.Flow.Take();
            stage.Flow.Leave();
            stage.Settings[NAMED] = "The Yard";
            stage.Line("map hall");

            Assert.That(stage.Settings[NAMED], Is.Empty);
            Assert.That(stage.Written(), Is.Empty);
        }

        [Test]
        public void WhenItCannotBeWrittenTheWayIsOpenAndTheTimeGoesOn()
        {
            GoAfter(0);
            stage.Travel();
            stage.Now = stage.Now.AddSeconds(900);
            // A folder has the name of the file.
            Directory.CreateDirectory(stage.Place($"save/somebody/newsave{1000000000 + 900:X8}.sav"));

            stage.Line("map hall");
            Assert.That(stage.Written(), Is.Empty);
            Assert.That(stage.Log, Is.Not.Empty);
            Taken(stage).IsNamed("hall");

            GoAfter(1);
            Assert.That(stage.Written(), Has.Length.EqualTo(1));
        }

        [Test]
        public void WithoutAPartyNobodyIsNamed()
        {
            stage.Story.Party.Members.Clear();
            stage.Settings[NAMED] = "The Yard";

            stage.Line("map hall");

            Assert.That(stage.Read(FIRST), Is.EqualTo(FlowSaves.FileOfStory("map hall", "The Yard", stage.Now, 5)));
        }

        [Test]
        public void TheWayBackFromAWatchedSceneIsOneBetweenScenes()
        {
            stage.Install("global/anoxsave12");
            stage.Flow.Watch(new SeenScene(12, "A scene", "ball"));
            stage.Travel();
            stage.Holds.Take(Holder.Scene, Things.Leader);
            stage.Pass(1);
            stage.Holds.LetGo(Holder.Scene, Things.Leader);
            stage.Now = stage.Now.AddSeconds(900);
            stage.Pass(3);

            string file = $"save/somebody/newsave{1000000000 + 900:X8}.sav";
            Assert.That(stage.Read(file), Is.EqualTo(FlowSaves.FileOfStory(
                "map black cinematic", "auto: black cinematic|(autosave) map black cinematic", stage.Now)));
        }

        // Goes into another level after a time.
        private void GoAfter(int seconds)
        {
            stage.Flow.Take();
            stage.Now = stage.Now.AddSeconds(seconds);
            stage.Line("map hall");
        }

        private static Way Taken(FlowStage of) => new Way(of.Flow.Take());

        private readonly struct Way
        {
            private readonly Journey journey;

            public Way(Journey journey) => this.journey = journey;

            public void IsNamed(string map)
            {
                Assert.That(journey?.MapName, Is.EqualTo(map).IgnoreCase);
                Assert.That(journey.Save, Is.Null);
                Assert.That(journey.IsNew, Is.True);
            }
        }
    }
}
