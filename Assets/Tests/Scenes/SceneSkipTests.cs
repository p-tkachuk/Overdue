using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>The player goes on without seeing a scene to its end.</summary>
    public sealed class SceneSkipTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);
        private static readonly Vector3 THERE = new Vector3(-300f, 40f, 0f);

        private static readonly ScriptText LONG = new ScriptText()
            .Orders((0f, "sequence=1:1"), (20f, "sequence=1:2"), (60f, "map=docks"));

        [Test]
        public void OnlyASceneWithAnEndCanBeSkipped()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Write("second", LONG).Enter();
            Assert.That(stage.Scenes.CanSkip, Is.False);
            stage.PlayBeside("second");
            Assert.That(stage.Scenes.CanSkip, Is.False);

            IScene loop = stage.Scenes.Play(new SceneOrder("first") { Loops = true });
            Assert.That(stage.Scenes.CanSkip, Is.False);
            loop.Stop();
            loop = stage.Play("first");
            Assert.That(stage.Scenes.CanSkip, Is.True);
            loop.Stop();
            Assert.That(stage.Scenes.CanSkip, Is.False);
        }

        [Test]
        public void ASkippedSceneDoesAllThatIsLeftAtOnce()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Enter();
            IScene scene = stage.Play("first", () => stage.Said.Add("then"));
            stage.Tick(3);
            stage.Scenes.Skip();

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; line map docks; then"));
            Assert.That((scene.IsPlaying, stage.Held), Is.EqualTo((false, Things.None)));
        }

        [Test]
        public void EverybodyIsWhereTheSceneWouldHaveLeftHim()
        {
            ScriptText script = new ScriptText()
                .Goes(1, (0f, HERE, Vector3.Zero), (3f, THERE, Vector3.Zero)).Stands(2, HERE).Stands(3, HERE)
                .Orders(1, (0f, "linkent=9:1;floor=1"), (2f, "animloop=5,b,1;swapmdl=models/other.mda,permanent"))
                .Orders(2, (0f, "linkent=PlayerChar0,2"), (4f, "newent=bird"))
                .Orders(3, (1f, "newent=bird;markmonster")).Lasts(5f);
            var ends = new List<string>();
            foreach (bool isSkipped in new[] { false, true })
            {
                SceneStage stage = new SceneStage().Write("first", script).Enter();
                Entity clerk = stage.Add("9:1", "clerk", HERE);
                stage.Play("first");
                stage.Tick(5);
                if (isSkipped)
                {
                    stage.Scenes.Skip();
                }

                stage.Tick(46);
                ends.Add(
                    $"{clerk.Place} {clerk.Angles} {clerk.Driver} {clerk.Look.Model} {clerk.Animation.Asked.Count} "
                    + $"{stage.Leader.Place} {stage.Leader.Driver} {stage.Level.Entities.Count}");
            }

            Assert.That(ends[1], Is.EqualTo(ends[0]));
            Assert.That(ends[0], Does.Contain("other").And.EndsWith("3"));
        }

        [Test]
        public void ScriptsThatTakeOverAreSkippedToo()
        {
            SceneStage stage = new SceneStage().Write("first", LONG)
                .Write("second", new ScriptText().Orders((0f, "sequence=2:1"), (30f, "sequence=2:2"))).Enter();
            stage.Dialogs.Say("chainscripts first second");
            stage.Play("first", () => stage.Said.Add("then"));
            stage.Tick(3);
            stage.Scenes.Skip();

            Assert.That(stage.Hear(), Is.EqualTo(
                "entry 1:1; entry 1:2; line map docks; then; entry 2:1; entry 2:2; then"));
            Assert.That(stage.Held, Is.EqualTo(Things.None));
        }

        [TestCase("hivebay/made_up_realintro", "hivebay/made_up_room")]
        [TestCase("HiveBay/Made_Up_Victory", "HiveBay/Made_Up_Room")]
        public void ASkipEndsWhereThePlayerPlays(string watched, string played)
        {
            SceneStage stage = new SceneStage().Write(watched, LONG)
                .Write(played, new ScriptText().Orders((0f, "sequence=2:1"), (30f, "sequence=2:2"))).Enter();
            stage.Dialogs.Say($"chainscripts {watched} {played}");
            stage.Dialogs.Say($"chainscripts {played} {played}");
            stage.Play(watched);
            stage.Tick(3);
            stage.Scenes.Skip();
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; line map docks; entry 2:1"));
            Assert.That((stage.Scenes.CanSkip, stage.Held & Things.View), Is.EqualTo((false, Things.View)));

            stage.Scenes.Skip();
            stage.Tick(290);
            Assert.That(stage.Hear(), Is.Empty, "It takes its time.");
            stage.Tick(20);
            Assert.That(stage.Hear(), Is.EqualTo("entry 2:2; entry 2:1"));
        }

        [Test]
        public void AllScenesAreSkippedButALoop()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Write("second", LONG).Write("third", LONG).Enter();
            IScene first = stage.Play("first");
            IScene loop = stage.Scenes.Play(new SceneOrder("third") { Loops = true });
            IScene second = stage.Play("second");
            stage.Hear();
            stage.Scenes.Skip();

            Assert.That((first.IsPlaying, loop.IsPlaying, second.IsPlaying), Is.EqualTo((false, true, false)));
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:2; line map docks; entry 1:2; line map docks"));
        }

        [Test]
        public void AScriptBesideTheGameIsNotSkipped()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Write("second", LONG).Enter();
            IScene other = stage.PlayBeside("second");
            stage.Play("first");
            stage.Hear();
            stage.Scenes.Skip();

            Assert.That((other.IsPlaying, stage.Hear()), Is.EqualTo((true, "entry 1:2; line map docks")));
        }

        [Test]
        public void ASceneThatBeginsMeanwhileIsNotSkipped()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Write("second", LONG).Enter();
            IScene second = null;
            stage.Requests.Entries["1:2"] = () =>
            {
                stage.Requests.Entries.Clear();
                second = stage.Play("second");
            };
            IScene first = stage.Play("first");
            stage.Scenes.Skip();

            Assert.That((first.IsPlaying, second.IsPlaying, stage.Scenes.CanSkip), Is.EqualTo((false, true, true)));
        }

        [Test]
        public void TheWayBackOfASkippedSceneIsNotSeenButTakesItsTime()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Enter();
            IScene scene = stage.Scenes.Play(
                new SceneOrder("first") { GlidesBack = true, Then = () => stage.Said.Add("then") });
            stage.Tick(3);
            stage.Scenes.Skip();
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; line map docks; center; zip"));
            Assert.That((stage.Held, stage.Scenes.CanSkip), Is.EqualTo((Things.Leader | Things.Pointer, false)));

            stage.Tick(9);
            Assert.That((stage.Hear(), scene.IsPlaying), Is.EqualTo(("", true)));
            stage.Tick(5);
            Assert.That((stage.Hear(), scene.IsPlaying, stage.Held), Is.EqualTo(("then", false, Things.None)));
        }

        [Test]
        public void ASceneThatIsLeftIsSeenWhileTheOtherGoesBackUnseen()
        {
            SceneStage stage = new SceneStage()
                .Write("first", LONG).Write("second", new ScriptText().Stands(0, HERE).Lasts(9f)).Enter();
            stage.Scenes.Play(new SceneOrder("first") { GlidesBack = true });
            stage.Scenes.Skip();
            stage.Play("second");
            stage.Tick(3);
            Assert.That(stage.Held & Things.View, Is.EqualTo(Things.View));
            SceneStage.AreNear(stage.Eye.Place, HERE);
        }

        [Test]
        public void AScriptThatIsStoppedByItsOwnCommandIsNoTrouble()
        {
            SceneStage stage = new SceneStage().Write("first", LONG).Enter();
            stage.Requests.Entries["1:2"] = () => stage.Dialogs.Say("stopscene *");
            IScene scene = stage.Play("first", () => stage.Said.Add("then"));
            stage.Scenes.Skip();

            Assert.That((stage.Hear(), scene.IsPlaying), Is.EqualTo(("entry 1:1; entry 1:2", false)));
        }

        [Test]
        public void ASceneOfFiveMinutesIsSkippedWithoutAWait()
        {
            // 30 actors walk on the floor. The limit is wide, as other programs may run meanwhile.
            var script = new ScriptText();
            for (int actor = 0; actor < 30; actor++)
            {
                script.Walks(actor, THERE, HERE, 300f).Orders(actor, (0f, "newent=bird;floor=1"));
            }

            SceneStage stage = new SceneStage().Write("first", script).Enter();
            IScene scene = stage.Play("first");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            stage.Scenes.Skip();

            Assert.That(scene.IsPlaying, Is.False);
            Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
        }
    }
}
