using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>How a script ends, goes round, hands over, or is stopped.</summary>
    public sealed class SceneEndTests
    {
        private static readonly Vector3 HERE = new Vector3(10f, 20f, 30f);

        /// <summary>Half a second, with a command at both ends.</summary>
        private static ScriptText Says(string first, string last) =>
            new ScriptText().Orders((0f, $"sequence={first}"), (0.5f, $"sequence={last}"));

        [Test]
        public void AtItsEndAllIsLetGoAndThenWhatFollowsRuns()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkent=9:1")).Lasts(0.5f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            string then = null;
            IScene scene = stage.Play("first", () => then = $"{stage.Held} {clerk.Driver}");
            stage.Tick(4);
            Assert.That((then, scene.IsPlaying), Is.EqualTo(((string)null, true)));

            stage.Tick();
            Assert.That((then, scene.IsPlaying), Is.EqualTo(("None Nobody", false)));
        }

        [Test]
        public void ALoopRunsWhatFollowsEachTimeAndBeginsAgain()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2")).Enter();
            IScene scene = stage.Scenes.Play(
                new SceneOrder("first") { IsAmbient = true, Loops = true, Then = () => stage.Said.Add("then") });
            stage.Tick(5);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; then"));

            stage.Tick(5);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; then"));
            Assert.That(scene.IsPlaying, Is.True);
        }

        [Test]
        public void ALoopsNewStartComesWithTheNextTick()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2")).Enter();
            stage.Scenes.Play(new SceneOrder("first") { Loops = true });
            stage.Tick(5);
            stage.Said.Clear();
            stage.Tick();

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1"));
        }

        [Test]
        public void ALoopWhoseFollowerStopsItIsOver()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2")).Enter();
            IScene scene = null;
            scene = stage.Scenes.Play(new SceneOrder("first") { Loops = true, Then = () => scene.Stop() });
            stage.Tick(12);

            Assert.That((scene.IsPlaying, stage.Held), Is.EqualTo((false, Things.None)));
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2"));
        }

        [Test]
        public void AChainedScriptTakesOverInTheSameTick()
        {
            // The second one walks 100 units a second, and has made its first step when the first is over.
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkent=9:1")).Lasts(0.5f))
                .Write("second", new ScriptText().Walks(1, HERE, HERE + new Vector3(100f, 0f, 0f), 1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.Dialogs.Say("chainscripts first second");
            stage.Play("first");
            stage.Tick(5);

            SceneStage.AreNear(clerk.Place, HERE + new Vector3(10f, 0f, 0f));
            stage.Tick();
            SceneStage.AreNear(clerk.Place, HERE + new Vector3(20f, 0f, 0f));
        }

        [Test]
        public void TheViewGoesToAChainedScriptFromWhereItWas()
        {
            var further = new Vector3(100f, 0f, 0f);
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(0, HERE).Lasts(0.5f))
                .Write("second", new ScriptText().Stands(0, HERE + further).Lasts(0.5f)).Enter();
            stage.Dialogs.Say("chainscripts first second");
            IScene first = stage.Play("first");
            stage.Tick(5);
            Assert.That(first.IsPlaying, Is.False);
            SceneStage.AreNear(stage.Eye.Place, HERE);

            stage.Frame(0.05f);
            SceneStage.AreNear(stage.Eye.Place, HERE + further * 0.5f);
        }

        [Test]
        public void AChainedScriptHasTheSameKindAndFollower()
        {
            SceneStage stage = new SceneStage()
                .Write("first", Says("1:1", "1:2")).Write("second", Says("2:1", "2:2")).Enter();
            stage.Scenes.Beginning = (_, name) => stage.Said.Add(name);
            stage.Dialogs.Say("chainscripts first second");
            stage.Play("first", () => stage.Said.Add($"then {stage.Held != Things.None}"));
            stage.Tick(12);

            Assert.That(stage.Hear(), Is.EqualTo(
                "first; entry 1:1; entry 1:2; then True; entry 2:1; entry 2:2; then False"));
        }

        [Test]
        public void AChainedAmbientScriptIsAmbientToo()
        {
            SceneStage stage = new SceneStage()
                .Write("first", Says("1:1", "1:2")).Write("second", Says("2:1", "2:2")).Enter();
            stage.Dialogs.Say("chainscripts first second");
            stage.PlayBeside("first");
            stage.Tick(6);

            Assert.That(stage.Held, Is.EqualTo(Things.None));
            Assert.That(stage.Level.AmbientScenes, Is.EqualTo(new[] { "second" }));
        }

        [Test]
        public void AChainIsThereForTheNextTimeToo()
        {
            SceneStage stage = new SceneStage()
                .Write("first", Says("1:1", "1:2")).Write("second", Says("2:1", "2:2")).Enter();
            stage.Dialogs.Say("chainscripts first second");
            stage.Play("first");
            stage.Tick(12);
            stage.Said.Clear();
            stage.Play("first");
            stage.Tick(12);

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; entry 2:1; entry 2:2"));
        }

        [Test]
        public void AScriptThatTakesOverHasTheSameTwo()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2")).Write(
                "second", new ScriptText().Stands(1, HERE).Orders(1, (0f, "relent=source;hidden=1")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.Dialogs.Say("chainscripts first second");
            stage.Scenes.Play(new SceneOrder("first") { Source = clerk, Target = stage.Leader });
            Assert.That(clerk.Look.IsHidden, Is.False);
            stage.Tick(6);

            Assert.That(clerk.Look.IsHidden, Is.True);
        }

        [Test]
        public void OneThatIsOverWithItsFirstStepEndsInTheNextTick()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2"))
                .Write("second", new ScriptText().Orders((0f, "sequence=2:1"))).Enter();
            stage.Dialogs.Say("chainscripts first second");
            stage.Play("first", () => stage.Said.Add("then"));
            stage.Tick(5);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; then; entry 2:1"));
            Assert.That(stage.Held, Is.Not.EqualTo(Things.None));

            stage.Tick();
            Assert.That((stage.Hear(), stage.Held), Is.EqualTo(("then", Things.None)));
        }

        [Test]
        public void AChainGoesOnThroughSeveralAndTheLastTimeCounts()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2")).Write("second", Says("2:1", "2:2"))
                .Write("third", Says("3:1", "3:2")).Enter();
            stage.Dialogs.Say("chainscripts first third");
            stage.Dialogs.Say("chainscripts first second third");
            stage.Play("first");
            stage.Tick(16);

            Assert.That(
                stage.Hear(),
                Is.EqualTo("entry 1:1; entry 1:2; entry 2:1; entry 2:2; entry 3:1; entry 3:2"));
        }

        [Test]
        public void WhenTheChainedScriptIsNotThereTheFirstJustEnds()
        {
            SceneStage stage = new SceneStage().Write("first", Says("1:1", "1:2")).Enter();
            stage.Dialogs.Say("chainscripts first nothing");
            int runs = 0;
            stage.Play("first", () => runs++);
            stage.Tick(8);

            Assert.That((runs, stage.Held), Is.EqualTo((1, Things.None)));
        }

        [Test]
        public void ActorsOfAChainedScriptKeepWhomTheyHaveAndTheOthersLetGo()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Stands(2, -HERE)
                    .Orders(1, (0f, "linkent=9:1;hidden=1;rotv=0,0,100")).Orders(2, (0f, "linkent=9:2;hidden=1"))
                    .Lasts(0.5f))
                .Write("second", new ScriptText().Stands(1, HERE * 2f).Lasts(1f)).Enter();
            Entity stays = stage.Add("9:1", "clerk", HERE);
            Entity goes = stage.Add("9:2", "clerk", HERE);
            stage.Dialogs.Say("chainscripts first second");
            stage.PlayBeside("first");
            stage.Tick(5);

            Assert.That((stays.Driver, goes.Driver), Is.EqualTo((Driver.Scene, Driver.Nobody)));
            Assert.That((stays.Look.IsHidden, goes.Look.IsHidden), Is.EqualTo((true, false)));
            SceneStage.AreNear(stays.Place, HERE * 2f);
            Assert.That(stays.Angles.Z, Is.EqualTo(60f).Within(0.1f), "Five ticks, and one of the second script.");

            stage.Tick(10);
            Assert.That((stays.Driver, stays.Look.IsHidden), Is.EqualTo((Driver.Nobody, false)));
        }

        [Test]
        public void OneTurnsNoMoreWhenTheChainedScriptDoesNotHaveHisActor()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "rotv=0,0,100;floor=1")).Lasts(0.5f))
                .Write("second", new ScriptText().Lasts(0.5f))
                .Write("third", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkent=9:1,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.Dialogs.Say("chainscripts first second third");
            stage.PlayBeside("first");
            stage.Tick(14);

            Assert.That(clerk.Driver, Is.EqualTo(Driver.Scene));
            SceneStage.AreNear(clerk.Place, HERE);
            Assert.That(clerk.Angles.Z, Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void AScriptThatHasBeenStoppedEndsWithoutWhatFollows()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkent=9:1;hidden=1")).Lasts(1f))
                .Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            int runs = 0;
            IScene scene = stage.Play("first", () => runs++);
            stage.Tick(2);
            scene.Stop();

            Assert.That((scene.IsPlaying, stage.Held, runs), Is.EqualTo((false, Things.None, 0)));
            Assert.That((clerk.Driver, clerk.Look.IsHidden), Is.EqualTo((Driver.Nobody, false)));
            stage.Tick(12);
            Assert.That(runs, Is.EqualTo(0));
            Assert.DoesNotThrow(scene.Stop);
        }

        [Test]
        public void AfterItsOwnCommandHasStoppedItNothingMoreIsDone()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Orders((0.2f, "sequence=1:1;sequence=1:2"))).Enter();
            stage.Requests.Entries["1:1"] = () => stage.Dialogs.Say("stopscene first");
            int runs = 0;
            IScene scene = stage.Play("first", () => runs++);
            stage.Tick(4);

            Assert.That((stage.Hear(), runs, scene.IsPlaying), Is.EqualTo(("entry 1:1", 0, false)));
        }

        [Test]
        public void WhatBeginsInATickWaitsForTheNext()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Orders((0.2f, "sequence=1:1")).Lasts(1f))
                .Write("second", new ScriptText().Orders((0f, "sequence=2:0"), (0.1f, "sequence=2:1")).Lasts(1f))
                .Enter();
            stage.Requests.Entries["1:1"] = () => stage.PlayBeside("second");
            stage.Play("first");
            stage.Tick(2);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 2:0"));

            stage.Tick();
            Assert.That(stage.Hear(), Is.EqualTo("entry 2:1"));
        }

        [Test]
        public void AnotherLevelForgetsAllThatPlays()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkent=9:1;hidden=1")).Lasts(1f))
                .Write("second", Says("2:1", "2:2")).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.Dialogs.Say("chainscripts second first");
            int runs = 0;
            IScene scene = stage.Play("first", () => runs++);
            stage.Tick(2);
            stage.Change();
            stage.Tick(12);

            Assert.That((runs, scene.IsPlaying, stage.Held), Is.EqualTo((0, false, Things.None)));
            Assert.That(clerk.Look.IsHidden, Is.True, "Nothing is written into the old level.");
            scene = stage.Play("second");
            stage.Tick(8);
            Assert.That((scene.IsPlaying, stage.Held), Is.EqualTo((false, Things.None)), "It is chained no more.");
        }
    }
}
