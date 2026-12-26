using System.Numerics;
using System.Text;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Scenes;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What happens as a script begins, or does not.</summary>
    public sealed class SceneBeginTests
    {
        private const Things ALL = Things.Leader | Things.View | Things.Pointer;

        private static readonly Vector3 HERE = new Vector3(10f, 20f, 30f);

        private static readonly ScriptText SAYS = new ScriptText().Orders((0f, "sequence=1:1"), (1f, "sequence=1:2"));

        [TestCase("first")]
        [TestCase("FIRST")]
        [TestCase("first.s")]
        public void AScriptIsFoundByItsName(string name)
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();

            Assert.That(stage.Play(name), Is.Not.Null);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1"));
        }

        [Test]
        public void ANameMayHaveAFolder()
        {
            SceneStage stage = new SceneStage().Write("birds/second", SAYS).Enter();

            Assert.That(stage.Play("birds/second"), Is.Not.Null);
        }

        [Test]
        public void WhenAScriptIsNotThereWhatFollowsRunsAtOnce()
        {
            SceneStage stage = new SceneStage().Enter();
            int runs = 0;

            Assert.That(stage.Play("nothing", () => runs++), Is.Null);
            Assert.That((runs, stage.Log.Count, stage.Held), Is.EqualTo((1, 1, Things.None)));
        }

        [Test]
        public void WhenAScriptIsBrokenWhatFollowsRunsAtOnce()
        {
            SceneStage stage = new SceneStage().Enter();
            stage.Files.All["scripts/broken.s"] =
                Encoding.ASCII.GetBytes("script:Bad:18:1\nblock:Main:0\nnode:9:0:0\n");
            int runs = 0;

            Assert.That(stage.Play("broken", () => runs++), Is.Null);
            Assert.That((runs, stage.Held), Is.EqualTo((1, Things.None)));
        }

        [TestCase("first", "first")]
        [TestCase("first", "First")]
        public void WhatPlaysAlreadyIsNotPlayedOnceMore(string one, string other)
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            IScene first = stage.Play(one);
            stage.Said.Clear();
            int runs = 0;

            Assert.That(stage.PlayBeside(other), Is.Null);
            Assert.That(stage.Scenes.Play(new SceneOrder(other) { Then = () => runs++ }), Is.Null);
            Assert.That((runs, first.IsPlaying, stage.Hear()), Is.EqualTo((1, true, "")));
        }

        [Test]
        public void WhatPlaysBetweenTwoIsPlayedOnceMore()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            Entity other = stage.Add("9:1", "clerk", HERE);
            stage.Scenes.Play(new SceneOrder("first") { Source = stage.Leader, Target = other });

            Assert.That(stage.PlayBeside("first"), Is.Not.Null);
            Assert.That(stage.PlayBeside("first"), Is.Null, "The second one is played as it is written.");
        }

        [Test]
        public void WhatHasEndedCanBePlayedOnceMore()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            IScene first = stage.Play("first");
            stage.Tick(20);

            Assert.That(first.IsPlaying, Is.False);
            Assert.That(stage.Play("first"), Is.Not.Null);
        }

        [Test]
        public void ASceneIsToldOf()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText(12, "The title")).Enter();
            stage.Scenes.Beginning = (script, name) => stage.Said.Add($"{script.Id} {script.Title} {name}");
            stage.Play("First");
            stage.Tick(5);
            stage.PlayBeside("first");
            stage.Play("nothing");

            Assert.That(stage.Hear(), Is.EqualTo("12 The title First"));
        }

        [Test]
        public void ASceneIsToldOfBeforeAnythingOfItIsDone()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            stage.Scenes.Beginning = (_, __) => stage.Said.Add($"begins {stage.Held}");
            stage.Play("first");

            Assert.That(stage.Hear(), Is.EqualTo("begins None; entry 1:1"));
        }

        [Test]
        public void ASceneHoldsThePlayerAndAnAmbientScriptDoesNot()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Write("second", SAYS).Enter();
            stage.PlayBeside("second");
            Assert.That(stage.Held, Is.EqualTo(Things.None));

            stage.Play("first");
            Assert.That(stage.Held, Is.EqualTo(ALL));
        }

        [Test]
        public void TheCommandsOfTheStartAreCarriedOutAtOnceAndTheOthersInTheirTick()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            stage.Play("first");
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1"));

            stage.Tick(9);
            Assert.That(stage.Hear(), Is.EqualTo(""));
            stage.Tick();
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:2"));
        }

        [Test]
        public void EverybodyIsPutWhereTheScriptHasHimAtOnce()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(3, HERE).Orders(3, (0f, "linkent=9:1,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", new Vector3(900f, 0f, 0f));
            stage.Tick();
            stage.PlayBeside("first");

            SceneStage.AreNear(clerk.Place, HERE);
            SceneStage.AreNear(clerk.PlaceBefore, HERE);
        }

        [Test]
        public void ACameraWithoutAWayStaysAtThePlayersView()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            stage.Play("first");
            stage.Tick(2);

            SceneStage.AreNear(stage.Eye.Place, SceneStage.ATFIRST.Place);
            Assert.That(stage.Eye.FieldOfView, Is.EqualTo(SceneStage.FIELD).Within(0.1f));
        }

        [Test]
        public void ASceneStartsFromTheViewOfWhoHasIt()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            stage.Holds.Take(Holder.Talk, Things.View);
            stage.Views[Holder.Talk] = new Eye(HERE, new Vector3(0f, 45f, 0f), 70f);
            stage.Lens.Set(70f);
            stage.Play("first");
            stage.Tick(2);

            SceneStage.AreNear(stage.Eye.Place, HERE);
            Assert.That(stage.Eye.FieldOfView, Is.EqualTo(70f).Within(0.1f));
        }

        [Test]
        public void ASecondSceneStartsFromTheSameViewAsTheFirst()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).Lasts(3f)).Write("second", SAYS).Enter();
            stage.Play("first");
            stage.Tick(2);
            SceneStage.AreNear(stage.Eye.Place, HERE);

            stage.Play("second");
            stage.Tick(2);
            SceneStage.AreNear(stage.Eye.Place, SceneStage.ATFIRST.Place);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RightAfterASceneAnotherStartsFromTheLeader(bool isStopped)
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Write("second", SAYS).Enter();
            stage.View.Yaw = 40f;
            IScene first = stage.Play("first", () => stage.Play("second"));
            if (isStopped)
            {
                first.Stop();
                stage.Play("second");
            }

            stage.Tick(12);

            SceneStage.AreNear(stage.Eye.Place, stage.Leader.Place);
        }

        [Test]
        public void ItLooksFromTheLeaderTheWayThatThePlayersViewHas()
        {
            // The camera looks at one who comes from ahead of the first view to a place that lies the same way.
            var along = new Vector3(0.766f, 0.643f, 0f);
            SceneStage stage = new SceneStage().Write("first", SAYS).Enter();
            stage.Write("second", new ScriptText().Goes(0, (1f, stage.Leader.Place, Vector3.Zero)).LooksAt(0, 1)
                .Goes(1, (1f, stage.Leader.Place + along * 800f, Vector3.Zero)).Lasts(1f));
            stage.View.Yaw = 40f;
            stage.Play("first").Stop();
            stage.Play("second");
            for (int tick = 0; tick < 8; tick++)
            {
                stage.Tick();
                SceneStage.AreNear(stage.Eye.Angles, new Vector3(0f, 40f, 0f), 0.5f);
            }
        }

        [Test]
        public void AFrameAfterASceneAnotherStartsFromThePlayersViewAgain()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Write("second", SAYS).Enter();
            stage.Play("first");
            stage.Tick(10);
            stage.Play("second");
            stage.Tick(2);

            SceneStage.AreNear(stage.Eye.Place, SceneStage.ATFIRST.Place);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhenAWayBackEndsOnlyWhatFollowsAtOnceStartsFromTheLeader(bool isAtOnce)
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Write("second", SAYS).Enter();
            IScene first = stage.Scenes.Play(new SceneOrder("first")
            {
                GlidesBack = true, Then = () => { if (isAtOnce) { stage.Play("second"); } },
            });
            while (first.IsPlaying)
            {
                stage.Frame(0.05f);
            }

            if (!isAtOnce)
            {
                stage.Play("second");
            }

            stage.Tick(2);
            SceneStage.AreNear(stage.Eye.Place, isAtOnce ? stage.Leader.Place : SceneStage.BEHIND.Place);
        }

        [Test]
        public void InAnotherLevelASceneStartsFromThePlayersViewAgain()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS).Write("second", SAYS).Enter();
            stage.Play("first").Stop();
            stage.Change();
            stage.Play("second");
            stage.Tick(2);

            SceneStage.AreNear(stage.Eye.Place, SceneStage.ATFIRST.Place);
        }

        [Test]
        public void OfSeveralScenesTheLastOneIsSeen()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).Lasts(3f))
                .Write("second", new ScriptText().Stands(0, -HERE).Lasts(1f)).Enter();
            stage.Play("first");
            stage.Play("second");
            stage.Tick(5);
            SceneStage.AreNear(stage.Eye.Place, -HERE);
            stage.Tick(10);

            SceneStage.AreNear(stage.Eye.Place, HERE);
            Assert.That(stage.Held, Is.EqualTo(ALL));
        }

        [Test]
        public void PlacesBetweenTwoAreSeenFromThem()
        {
            // At the target's place as the source sees it: the middle of its cylinder, at half its height.
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().StandsBetween(2, new Vector3(0f, 0f, 0.5f), 2)
                    .Orders(2, (0f, "linkent=9:2,2")).Lasts(1f)).Enter();
            Entity target = stage.Add("9:1", "clerk", new Vector3(100f, 200f, 0f));
            Entity moved = stage.Add("9:2", "clerk", new Vector3(900f, 0f, 0f));
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Source = stage.Leader, Target = target });

            SceneStage.AreNear(moved.Place, new Vector3(100f, 200f, 32f));
        }

        [Test]
        public void WithOnlyOneOfTheTwoItIsPlayedAsWritten()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().StandsBetween(2, new Vector3(0f, 0f, 0.5f), 2)
                    .Orders(2, (0f, "linkent=9:2,2")).Lasts(1f)).Enter();
            Entity target = stage.Add("9:1", "clerk", new Vector3(100f, 200f, 0f));
            Entity moved = stage.Add("9:2", "clerk", new Vector3(900f, 0f, 0f));
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Target = target });

            SceneStage.AreNear(moved.Place, Vector3.Zero);
        }

        [Test]
        public void WithoutALevelNothingIsPlayed()
        {
            SceneStage stage = new SceneStage().Write("first", SAYS);
            int runs = 0;

            Assert.That(stage.Play("first", () => runs++), Is.Null);
            stage.Dialogs.Say("playscene first 0 5:5");
            stage.Tick();
            stage.Scenes.Skip();
            Assert.That(
                (runs, stage.Hear(), stage.Held, stage.Scenes.CanSkip), Is.EqualTo((0, "", Things.None, false)));
        }
    }
}
