using NUnit.Framework;
using Overdue.Flow;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>A scene is watched once more, and then the player is at the menu (section 6 of the spec).</summary>
    public sealed class WatchTests
    {
        private const string VIEWING = "anox_viewing_a_cinematic";

        private static readonly SeenScene SCENE = new SeenScene(5, "First", "battle/hall_first");

        [Test]
        public void ItsSaveIsLoadedAndItsScriptIsPlayed()
        {
            using var stage = new FlowStage();
            stage.Install("global/anoxsave5");

            Assert.That(stage.Flow.Watch(SCENE), Is.True);
            Journey journey = stage.Travel();

            Assert.That(journey.Save?.Comment, Is.EqualTo("comment of global/anoxsave5"));
            Assert.That(journey.Entry, Is.Null);
            Assert.That(stage.Numbers.Number(VIEWING), Is.EqualTo(1));
            stage.Console.Run();
            Assert.That(stage.Console.Others, Is.EqualTo(new[] { "ui_playscene battle/hall_first" }));
        }

        [Test]
        public void WithoutItsSaveNothingHappens()
        {
            using var stage = new FlowStage();

            Assert.That(stage.Flow.Watch(SCENE), Is.False);
            Assert.That(stage.Flow.Take(), Is.Null);

            // Nor does the next level take it for the one of the scene.
            stage.Flow.Go("hall", null);
            stage.Travel();
            Assert.That(stage.Numbers.Number(VIEWING), Is.Zero);
        }

        [Test]
        public void WhenAnotherWayCameFirstNothingIsWatched()
        {
            using var stage = new FlowStage();
            stage.Install("global/anoxsave5");
            stage.Flow.Go("hall", null);
            stage.Flow.Watch(SCENE);
            stage.Travel();

            stage.Console.Run();
            Assert.That(stage.Console.Others, Is.Empty);
            Assert.That(stage.Numbers.Number(VIEWING), Is.Zero);
            stage.Flow.Note(5, "First", "a");
            Assert.That(stage.Written(), Is.Not.Empty);
        }

        [Test]
        public void TwoSecondsAfterItThePlayerIsBackInTheBlackMap()
        {
            using FlowStage stage = Watching();
            stage.Numbers.Set("anox_interface_active", 1);
            stage.Numbers.Set("gamestart", 1);
            Play(stage, 5);

            stage.Pass(1.8);
            Assert.That(stage.Flow.Take(), Is.Null);
            stage.Pass(5, isStill: true);
            Assert.That(stage.Flow.Take(), Is.Null);
            stage.Pass(0.4);

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.MapName, Is.EqualTo("black"));
            Assert.That(journey.IsBetweenScenes, Is.True);
            Assert.That(stage.Numbers.Numbers, Is.Empty);
        }

        [Test]
        public void ItIsOverOnlyOnce()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);
            stage.Pass(3);
            stage.Travel();

            stage.Pass(5);

            Assert.That(stage.Flow.Take(), Is.Null);
        }

        [Test]
        public void ItIsNotOverBeforeItHasBegun()
        {
            using FlowStage stage = Watching();

            stage.Pass(5);
            Assert.That(stage.Flow.Take(), Is.Null);

            Play(stage, 1);
            stage.Pass(1.8);
            Assert.That(stage.Flow.Take(), Is.Null);
        }

        [Test]
        public void ATalkIsNoScene()
        {
            using FlowStage stage = Watching();
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Pass(1);
            stage.Holds.Clear();
            stage.Pass(5);

            Assert.That(stage.Flow.Take(), Is.Null);
        }

        [Test]
        public void AnotherSceneSoonAfterItIsWatchedToo()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);
            stage.Pass(1.5);
            Play(stage, 1);

            stage.Pass(1.5);
            Assert.That(stage.Flow.Take(), Is.Null);

            stage.Pass(1);
            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("black"));
        }

        [Test]
        public void ItGoesOnInTheNextLevel()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);
            stage.Pass(1.5);
            stage.Line("map yard cinematic");
            stage.Travel();

            stage.Pass(1.5);
            Assert.That(stage.Flow.Take(), Is.Null);
            Assert.That(stage.Numbers.Number(VIEWING), Is.EqualTo(1));
            stage.Console.Run();
            Assert.That(stage.Console.Others, Is.EqualTo(new[] { "ui_playscene battle/hall_first" }), "Only once.");

            stage.Pass(1);
            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("black"));
        }

        [Test]
        public void ItIsNotOverWhileThePlayerIsOnHisWay()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);
            stage.Pass(1.9);
            stage.Line("map yard");
            stage.Pass(0.5);

            Assert.That(stage.Travel()?.MapName, Is.EqualTo("yard"));
            Assert.That(stage.Numbers.Number(VIEWING), Is.EqualTo(1));

            stage.Pass(3);
            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("black"));
            Assert.That(stage.Numbers.Number(VIEWING), Is.EqualTo(0));
        }

        [Test]
        public void AnotherOneIsWatchedLikeTheFirst()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);
            stage.Pass(3);
            stage.Travel();

            stage.Flow.Watch(SCENE);
            stage.Travel();
            stage.Pass(5);
            Assert.That(stage.Flow.Take(), Is.Null);

            Play(stage, 1);
            stage.Pass(3);
            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("black"));
        }

        [Test]
        public void ASaveThatIsNotThereDoesNotEndIt()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);

            stage.Flow.Load("nothing");
            stage.Pass(3);

            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("black"));
        }

        [Test]
        public void AnotherGameEndsIt()
        {
            using FlowStage stage = Watching();
            Play(stage, 1);
            stage.Install("other/anoxsave1");
            stage.Flow.Load("other/1");
            stage.Travel();

            Play(stage, 1);
            stage.Pass(5);

            Assert.That(stage.Flow.Take(), Is.Null);
            Assert.That(stage.Numbers.Number(VIEWING), Is.Zero);
        }

        [Test]
        public void WhatIsWatchedIsNotNoted()
        {
            using FlowStage stage = Watching();

            stage.Flow.Note(5, "First", "a");
            Assert.That(stage.Written(), Is.Empty);

            Play(stage, 1);
            stage.Pass(3);
            stage.Travel();
            stage.Flow.Note(5, "First", "a");
            Assert.That(stage.Written(), Is.Not.Empty);
        }

        private static FlowStage Watching()
        {
            var stage = new FlowStage();
            stage.Install("global/anoxsave5");
            stage.Flow.Watch(SCENE);
            stage.Travel();
            return stage;
        }

        private static void Play(FlowStage stage, double seconds)
        {
            stage.Holds.Take(Holder.Scene, Things.Leader);
            stage.Pass(seconds);
            stage.Holds.LetGo(Holder.Scene, Things.Leader);
        }
    }
}
