using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>What somebody has in his hand.</summary>
    public sealed class SceneHandTests
    {
        private const string HAND = "hand_r";
        private const string GRIP = "grip";

        /// <summary>The clerk is the thing, and it is stuck to the guard.</summary>
        private static EffectStage Stuck(string more = null)
        {
            var stage = new EffectStage().Say("stickto=a,grip,2,hand_r", 0.1f);
            if (more != null)
            {
                stage.SayOfGuard(more, 1f);
            }

            GiveModels(stage);
            return stage.Play();
        }

        private static void GiveModels(EffectStage stage)
        {
            stage.GiveModel(stage.Clerk, "stick.md2").With(
                GRIP, new Vector3(1f, 2f, 3f), new Vector3(1f, 2f, 9f), new Vector3(4f, 4f, 3f));
            stage.GiveModel(stage.Guard, "guard.md2").With(
                HAND, new Vector3(5f, -8f, 40f), new Vector3(9f, -6f, 41f), new Vector3(5f, -7f, 48f));
        }

        /// <summary>The spots of both lie on each other.</summary>
        private static void Lies(EffectStage stage, Entity thing, string own, Entity holder, string his)
        {
            Spot spot = stage.Kit.Models.SpotOf(thing, own), hand = stage.Kit.Models.SpotOf(holder, his);
            SceneStage.AreNear(spot.First, hand.First, 0.02f);
            SceneStage.AreNear(
                Vector3.Normalize(spot.Second - spot.First), Vector3.Normalize(hand.Second - hand.First), 0.002f);
            SceneStage.AreNear(spot.Out, hand.Out, 0.002f);
        }

        /// <summary>Where one sees the thing shortly after the next tick, as it goes between two ticks.</summary>
        private static Vector3 SeenAfterTheNextTick(EffectStage stage)
        {
            stage.Tick().Stage.Frame(0.01f);
            return Vector3.Lerp(stage.Clerk.PlaceBefore, stage.Clerk.Place, 0.1f);
        }

        [Test]
        public void AThingIsInHisHand()
        {
            var stage = Stuck();
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
            Lies(stage.Tick(), stage.Clerk, GRIP, stage.Guard, HAND);
            Assert.That(stage.Clerk.Look.SeenWith, Is.SameAs(stage.Guard));
        }

        [Test]
        public void ItGoesWhereverTheHandGoes()
        {
            var stage = Stuck().Tick();
            stage.Guard.PutAt(EffectStage.NOWHERE, new Vector3(20f, 130f, -40f));
            stage.Guard.Look.Moment = new Moment(2, 3, 0.25f);
            stage.Guard.Look.Scale = new Vector3(2f, 1f, 1.5f);
            stage.Guard.Look.Offset = Vector3.UnitX * 7f;
            stage.Stage.Frame(0f);
            Lies(stage, stage.Clerk, GRIP, stage.Guard, HAND);
            Assert.That((stage.Clerk.PlaceBefore, stage.Clerk.AnglesBefore),
                Is.EqualTo((stage.Clerk.Place, stage.Clerk.Angles)));
        }

        [Test]
        public void ItIsWhereTheHolderIsDrawn()
        {
            var stage = Stuck().Tick();
            Vector3 before = stage.Clerk.Place;
            stage.Guard.MoveTo(EffectStage.THERE + Vector3.UnitY * 40f, Vector3.Zero);
            stage.Stage.Frame(0.05f);
            SceneStage.AreNear(stage.Clerk.Place, before + Vector3.UnitY * 20f, 0.02f);
        }

        [Test]
        public void ItsSizeIsItsOwn()
        {
            var stage = Stuck();
            stage.Clerk.Look.Scale = new Vector3(1f, 2f, 3f);
            stage.Clerk.Look.ScalesWhole = true;
            stage.Clerk.Look.Offset = Vector3.UnitY * 5f;
            stage.Clerk.Look.Moment = new Moment(4);
            Lies(stage.Tick(), stage.Clerk, GRIP, stage.Guard, HAND);
            Assert.That(stage.Clerk.Look.Scale, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void SomethingIsStuckToWhatIsStuck()
        {
            var stage = new EffectStage().Say("stickto=b,grip,2,top", 0.1f).SayOfGuard("stickto=a,grip,3,hand_r", 0.1f)
                .SayOfNobody("linkent=9:3");
            Entity holder = stage.Stage.Add("9:3", "holder", EffectStage.NOWHERE);
            stage.GiveModel(stage.Clerk, "small.md2").With(GRIP, Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
            stage.GiveModel(stage.Guard, "large.md2").With(GRIP, Vector3.UnitY, Vector3.UnitX, Vector3.One)
                .With("top", Vector3.UnitZ * 30f, Vector3.One * 33f, Vector3.UnitY * 9f);
            stage.GiveModel(holder, "holder.md2").With(HAND, Vector3.One * 10f, Vector3.UnitZ, Vector3.UnitX * 5f);
            stage.Play().Tick();
            foreach (float yaw in new[] { 0f, 70f, 200f })
            {
                holder.PutAt(EffectStage.NOWHERE, new Vector3(0f, yaw, 0f));
                stage.Stage.Frame(0f);
                Lies(stage, stage.Guard, GRIP, holder, HAND);
                Lies(stage, stage.Clerk, GRIP, stage.Guard, "top");
            }
        }

        [Test]
        public void ItIsLetGo()
        {
            var stage = Stuck("unstick=a").Tick(9);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Not.Null);
            stage.Tick(2);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
            SceneStage.AreNear(stage.Tick().Clerk.Place, EffectStage.HERE);
        }

        [Test]
        public void ItIsNotSeenOnTheWayOutOfTheHand()
        {
            var stage = Stuck("unstick=a").Tick(9);
            SceneStage.AreNear(SeenAfterTheNextTick(stage), EffectStage.HERE);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
        }

        /// <summary>
        /// A dialog has sent it somewhere just before it came into the hand, which then goes out of sight.
        /// </summary>
        [TestCase(0, 0f, 0f)]
        [TestCase(1, 0f, 40f)]
        [TestCase(2, 40f, 40f)]
        public void WhatADialogHasSentGlidesOnWhenItIsOutOfTheHand(int ticks, float from, float to)
        {
            var stage = new EffectStage();
            GiveModels(stage);
            stage.Stage.Enter();
            stage.Tick();
            stage.Clerk.GlideTo(EffectStage.HERE + Vector3.UnitX * 40f, Vector3.UnitY * 40f);
            ((IHands)stage.Stage.Scenes).Hold(stage.Clerk, GRIP, stage.Guard, HAND);
            stage.Stage.Frame(0f);
            Lies(stage, stage.Clerk, GRIP, stage.Guard, HAND);

            stage.Guard.Look.IsHidden = true;
            stage.Tick(ticks).Stage.Frame(0f);

            Assert.That(stage.Clerk.Place, Is.EqualTo(EffectStage.HERE + Vector3.UnitX * 40f));
            Assert.That((stage.Clerk.PlaceBefore, stage.Clerk.PlaceNext), Is.EqualTo(
                (EffectStage.HERE + Vector3.UnitX * from, EffectStage.HERE + Vector3.UnitX * to)));
            Assert.That((stage.Clerk.AnglesBefore.Y, stage.Clerk.AnglesNext.Y), Is.EqualTo((from, to)));
        }

        /// <summary>Its script has it go ten units in each tick, also while it is held.</summary>
        [Test]
        public void ItIsOnItsScriptsWayAsSoonAsItIsLetGo()
        {
            var stage = new EffectStage();
            GiveModels(stage);
            stage.Stage.Write("carried", new ScriptText()
                .Walks(0, EffectStage.HERE, EffectStage.HERE + Vector3.UnitY * 500f, 5f).Stands(1, EffectStage.THERE)
                .Orders(0, (0f, "linkent=9:1"), (0.1f, "stickto=a,grip,2,hand_r"))
                .Orders(1, (0f, "linkent=9:2"), (1f, "unstick=a")).Lasts(9f)).Enter().PlayBeside("carried");
            stage.Tick(9);
            Assert.That(stage.Clerk.Look.SeenWith, Is.SameAs(stage.Guard));
            Vector3 seen = SeenAfterTheNextTick(stage);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
            SceneStage.AreNear(seen, stage.Clerk.Place - Vector3.UnitY * 9f, 0.01f);
            Assert.That(seen.Y, Is.InRange(EffectStage.HERE.Y + 50f, EffectStage.HERE.Y + 150f));
        }

        [TestCase("unstick=b")]
        [TestCase("unstick=A")]
        [TestCase("unlink")]
        public void ItIsStillHeld(string order)
        {
            var stage = Stuck(order).Tick(20);
            Assert.That(stage.Clerk.Look.SeenWith, Is.SameAs(stage.Guard));
        }

        [Test]
        public void AnotherHoldersNamesAreHisOwn()
        {
            var stage = new EffectStage().Say("stickto=a,#0,2,#0;unstick=a", 0.1f);
            stage.GiveModel(stage.Clerk, "stick.md2").With(GRIP, Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
            stage.GiveModel(stage.Guard, "guard.md2").With(HAND, Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
            Assert.That(stage.Play().Tick(2).Clerk.Look.SeenWith, Is.SameAs(stage.Guard));
        }

        [Test]
        public void ItIsNotStuckAnyMoreWhenItsScriptEnds()
        {
            var stage = Stuck().Tick(3);
            stage.Scene.Stop();
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
            SceneStage.AreNear(stage.Clerk.Place, EffectStage.HERE);
            SceneStage.AreNear(SeenAfterTheNextTick(stage), EffectStage.HERE);
        }

        [Test]
        public void ItIsNotStuckAnyMoreWhenTheHolderLeaves()
        {
            var stage = Stuck().Tick(3);
            stage.Stage.Level.Remove(stage.Guard);
            SceneStage.AreNear(SeenAfterTheNextTick(stage), EffectStage.HERE);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
        }

        [TestCase("hidden")]
        [TestCase("hand")]
        [TestCase("grip")]
        public void WithoutAHandItIsWhereItsScriptHasIt(string without)
        {
            var stage = Stuck().Tick(3);
            stage.Guard.Look.IsHidden = without == "hidden";
            Entity bare = without == "hand" ? stage.Guard : without == "grip" ? stage.Clerk : null;
            if (bare != null)
            {
                bare.Look.Model = null;
            }

            SceneStage.AreNear(SeenAfterTheNextTick(stage), EffectStage.HERE);
            Assert.That(stage.Clerk.Look.SeenWith, Is.SameAs(stage.Guard));
        }

        [TestCase("stickto=a,grip,3,hand_r")]
        [TestCase("stickto=a,grip,1,grip")]
        [TestCase("stickto=a,grip,0,hand_r")]
        [TestCase("stickto=a,grip,71,hand_r")]
        public void ThereIsNobodyToHoldIt(string order)
        {
            var stage = new EffectStage().Say(order, 0.1f);
            stage.GiveModel(stage.Clerk, "stick.md2").With(GRIP, Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
            stage.Play().Tick(2);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);
            SceneStage.AreNear(stage.Clerk.Place, EffectStage.HERE);
        }

        /// <summary>The guard's script ends while he has the thing, and puts another one into his other hand.</summary>
        [Test]
        public void WhatNoScriptGaveHimIsInHisHandWhateverScriptsDo()
        {
            var stage = new EffectStage().Say("stickto=a,grip,2,hand_l", 0.1f).SayOfGuard("unstick=a;unstick", 0.5f);
            Entity axe = stage.Stage.Add("9:4", "axe", EffectStage.NOWHERE);
            foreach (Entity thing in new[] { axe, stage.Clerk })
            {
                stage.GiveModel(thing, "stick.md2").With(GRIP, Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
            }

            stage.GiveModel(stage.Guard, "guard.md2")
                .With(HAND, new Vector3(5f, -8f, 40f), new Vector3(9f, -6f, 41f), new Vector3(5f, -7f, 48f))
                .With("hand_l", new Vector3(5f, 8f, 40f), new Vector3(9f, 6f, 41f), new Vector3(5f, 7f, 48f));
            stage.Play();

            ((IHands)stage.Stage.Scenes).Hold(axe, GRIP, stage.Guard, HAND);
            stage.Stage.Frame(0f);
            Lies(stage, axe, GRIP, stage.Guard, HAND);
            foreach (int ticks in new[] { 3, 6, 100 })
            {
                stage.Tick(ticks);
                stage.Guard.PutAt(EffectStage.NOWHERE, new Vector3(0f, ticks, 0f));
                stage.Stage.Frame(0f);
                Lies(stage, axe, GRIP, stage.Guard, HAND);
                Assert.That(axe.Look.SeenWith, Is.SameAs(stage.Guard));
            }

            Assert.That(stage.Scene.IsPlaying, Is.False);
        }

        [Test]
        public void ItEndsWhenOneOfTheTwoIsNotInTheLevelAnyMore()
        {
            var stage = new EffectStage();
            GiveModels(stage);
            stage.Stage.Enter();
            var hands = (IHands)stage.Stage.Scenes;
            hands.Hold(stage.Clerk, GRIP, stage.Guard, HAND);
            stage.Stage.Frame(0f);
            stage.Stage.Level.Remove(stage.Guard);
            stage.Stage.Frame(0f);
            Assert.That(stage.Clerk.Look.SeenWith, Is.Null);

            hands.Hold(stage.Clerk, GRIP, stage.Stage.Leader, HAND);
            stage.Stage.Level.Remove(stage.Clerk);
            Assert.DoesNotThrow(() => stage.Tick(2));
        }

        [Test]
        public void ABeamStartsFromAThingWhereItIsHeld()
        {
            var stage = new EffectStage().Say("stickto=a,#0,2,#0;beam=0,3,0,1,0,0,1,1,0,0,1000,4,4,0,0,0,0", 0.1f)
                .SayOfNobody("linkent=9:3");
            stage.Stage.Add("9:3", "holder", EffectStage.NOWHERE);
            stage.GiveModel(stage.Clerk, "stick.md2").With(GRIP, Vector3.Zero, Vector3.UnitZ, Vector3.UnitY);
            stage.GiveModel(stage.Guard, "guard.md2")
                .With(HAND, Vector3.UnitZ * 40f, Vector3.UnitZ * 50f, Vector3.UnitY);
            var patch = stage.Play().Tick().Shown.Patches.Single();
            SceneStage.AreNear(
                (patch.First.Place + patch.Fourth.Place) / 2f, EffectStage.THERE + Vector3.UnitZ * 40f, 0.02f);
        }
    }
}
