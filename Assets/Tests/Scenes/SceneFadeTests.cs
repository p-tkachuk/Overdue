using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What goes over: how much is seen of somebody, his colour, and his glow.</summary>
    public sealed class SceneFadeTests
    {
        private static readonly Vector3 GREY = new Vector3(0.4f, 0.4f, 0.4f);

        private static EffectStage Played(string order)
        {
            var stage = new EffectStage().Say(order);
            stage.Clerk.Look.Alpha = 0.8f;
            stage.Clerk.Look.Lighting = new Lighting(3, GREY, null);
            return stage.Play();
        }

        [TestCase("alpha=.3,0", 0.3f, Blend.Covers)]
        [TestCase("alpha=.3,1", 0.3f, Blend.Adds)]
        [TestCase("alpha=.3,2", 0.3f, Blend.Mixes)]
        [TestCase("alpha=.3,5", 0.3f, Blend.Adds)]
        [TestCase("alpha=.3", 0.8f, Blend.Covers)]
        [TestCase("alphalerp=0,1,2,0", 0.5f, Blend.Mixes)]
        [TestCase("alphalerp=0,1,2,1", 0.5f, Blend.Adds)]
        [TestCase("alphalerp=1,.5,2,2", 0.75f, Blend.Mixes)]
        [TestCase("alphalerp=-1,0,2,2", 0.4f, Blend.Mixes)]
        [TestCase("alphalerp=0,3,2,2", 1f, Blend.Mixes)]
        public void HeIsSeenThrough(string order, float expected, Blend blend)
        {
            var stage = Played(order).Tick(10);
            Assert.That(stage.Clerk.Look.Alpha, Is.EqualTo(expected).Within(0.001f));
            Assert.That(stage.Clerk.Look.Blend, Is.EqualTo(blend));
        }

        [Test]
        public void ItGoesOverBetweenTheTicksToo()
        {
            var stage = Played("alphalerp=0,1,1,2").Tick(2);
            Assert.That(stage.Clerk.Look.Alpha, Is.EqualTo(0.2f).Within(0.001f));
            stage.Stage.Frame(0.05f);
            Assert.That(stage.Clerk.Look.Alpha, Is.EqualTo(0.25f).Within(0.001f));
            stage.Stage.Frame(0f);
            Assert.That(stage.Clerk.Look.Alpha, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void ItStaysAsItIsAtTheEnd()
        {
            var stage = Played("alphalerp=0,.6,1,2").Tick(30);
            Assert.That((stage.Clerk.Look.Alpha, stage.Clerk.Look.Blend), Is.EqualTo((0.6f, Blend.Mixes)));
        }

        [Test]
        public void ANewOneTakesTheFirstOnesPlace()
        {
            var stage = new EffectStage().Say("alphalerp=0,1,5,2").Say("alphalerp=1,0,1,2", 1f).Play();
            Assert.That(stage.Tick(15).Clerk.Look.Alpha, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(stage.Tick(15).Clerk.Look.Alpha, Is.EqualTo(0f));
        }

        [Test]
        public void AnAlphaWaitsForNoneAndIsLostWhileItGoesOver()
        {
            var stage = new EffectStage().Say("alphalerp=0,1,1,2").Say("alpha=.1,0", 0.5f).Play().Tick(6);
            Assert.That(stage.Clerk.Look.Alpha, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(stage.Tick(10).Clerk.Look.Alpha, Is.EqualTo(1f));
        }

        [Test]
        public void AnAlphaDoesNotWaitForTheFadeOfAnother()
        {
            var stage = new EffectStage().Say("alphalerp=0,1,5,2").SayOfGuard("alpha=.3,2", 1f).Play().Tick(12);
            Assert.That(stage.Guard.Look.Alpha, Is.EqualTo(0.3f));
        }

        [Test]
        public void AnAlphaInTheVeryTickInWhichItIsOverCounts()
        {
            var stage = new EffectStage().Say("alphalerp=0,1,1,2").Say("alpha=.7,0", 1f).Play().Tick(10);
            Assert.That((stage.Clerk.Look.Alpha, stage.Clerk.Look.Blend), Is.EqualTo((0.7f, Blend.Covers)));
        }

        [Test]
        public void ItGoesOnWhenTheScriptHasEnded()
        {
            var stage = Played("alphalerp=0,1,2,2");
            stage.Scene.Stop();
            Assert.That(stage.Tick(10).Clerk.Look.Alpha, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(stage.Tick(10).Clerk.Look.Alpha, Is.EqualTo(1f));
        }

        [TestCase("colorlerp=1,.5,0,0,.5,1,2", 0.5f, 0.5f, 0.5f, 0f, 0.5f, 1f)]
        [TestCase("colorlerp=0,0,0,1,0,.2,2", 0.5f, 0f, 0.1f, 1f, 0f, 0.2f)]
        [TestCase("colorlerp=1,1,1,0,0,0,2", 0.5f, 0.5f, 0.5f, 0f, 0f, 0f)]
        [TestCase("colorlerp=-1,-1,-1,1,.4,.4,2", 0.5f, 0.2f, 0.2f, 1f, 0.4f, 0.4f)]
        public void HisColourGoesOver(string order, float r, float g, float b, float r2, float g2, float b2)
        {
            var stage = Played(order).Tick(10);
            SceneStage.AreNear(EffectStage.LitBy(stage.Clerk).Color, new Vector3(r, g, b), 0.001f);
            SceneStage.AreNear(EffectStage.LitBy(stage.Tick(20).Clerk).Color, new Vector3(r2, g2, b2), 0.001f);
            Assert.That(EffectStage.LitBy(stage.Clerk).Number, Is.EqualTo(3));
        }

        [TestCase("glowlerp=1,1,1,1,1,1,0,0,.8,.2,2,1", 0.5f, 0.5f, 0f)]
        [TestCase("glowlerp=1,1,1,1,1,1,0,0,.2,.8,2,1", 0.5f, 0.5f, 1f)]
        [TestCase("glowlerp=1,1,1,1,1,1,0,0,.4,.4,2,1", 0.4f, 0.5f, 1f)]
        public void HeGlowsForAWhile(string order, float half, float colorAtHalf, float colorAtEnd)
        {
            var stage = Played(order).Tick(10);
            Assert.That(stage.Clerk.Look.Glow, Is.EqualTo(half).Within(0.001f));
            SceneStage.AreNear(EffectStage.LitBy(stage.Clerk).Color, Vector3.One * colorAtHalf, 0.001f);
            Assert.That(stage.Stage.Level.Lights.Glows, Is.Empty);
            stage.Tick(10);
            Assert.That(stage.Clerk.Look.Glow, Is.EqualTo(0f));
            SceneStage.AreNear(EffectStage.LitBy(stage.Clerk).Color, Vector3.One * colorAtEnd, 0.001f);
        }

        [Test]
        public void HisGlowThrowsALight()
        {
            var stage = new EffectStage().Say("glowlerp=1,0,0,0,0,1,50,151,0,1,1,0");
            var other = new Glow(Vector3.One, 20f, Vector3.One);
            stage.Stage.Level.Lights.Glows.Add(other);
            stage.Play().Tick(4);
            stage.Clerk.MoveTo(EffectStage.HERE + Vector3.UnitY * 10f, Vector3.Zero);
            stage.Stage.Frame(0.05f);
            Glow[] glows = stage.Stage.Level.Lights.Glows.ToArray();
            Assert.That((glows.Length, glows.Contains(other)), Is.EqualTo((2, true)));
            Glow his = glows.Single(one => !one.Equals(other));
            SceneStage.AreNear(his.Place, EffectStage.HERE + Vector3.UnitY * 5f, 0.01f);
            SceneStage.AreNear(his.Color, new Vector3(0.55f, 0f, 0.45f), 0.001f);
            Assert.That(his.Reach, Is.EqualTo(95.45f).Within(0.6f));
            stage.Tick(10);
            Assert.That(stage.Stage.Level.Lights.Glows, Is.EqualTo(new[] { other }));
        }

        [Test]
        public void AGlowIsEnded()
        {
            var stage = new EffectStage()
                .Say("lighting=0,.5,.5,.5;glowlerp=1,1,1,1,1,1,60,60,1,0,5,1").Say("setglow=0,0", 1f).Play();
            Assert.That(stage.Tick(9).Clerk.Look.Glow, Is.GreaterThan(0f));
            stage.Tick(5);
            Assert.That((stage.Clerk.Look.Glow, EffectStage.LitBy(stage.Clerk).Color), Is.EqualTo((0f, Vector3.Zero)));
            Assert.That(stage.Stage.Level.Lights.Glows, Is.Empty);
        }

        [Test]
        public void HisPicturesDriftAndASquareHasItsColour()
        {
            var stage = Played("scrolltex=.25,-2;procval=4227327");
            Assert.That(stage.Clerk.Look.Drift, Is.EqualTo(new Vector2(0.25f, -2f)));
            SceneStage.AreNear(stage.Clerk.Look.SquareColor, new Vector3(255f, 128f, 64f) / 255f, 0.001f);
        }

        [Test]
        public void ThePartyIsSeenAsASceneBegins()
        {
            foreach (bool isScene in new[] { true, false })
            {
                var stage = new EffectStage();
                stage.Stage.Level.Companions[1] = stage.Guard;
                foreach (var one in new[] { stage.Stage.Leader, stage.Guard, stage.Clerk })
                {
                    one.Look.Blend = Blend.Mixes;
                    one.Look.Alpha = 0.2f;
                }

                stage.Play(isScene);
                (Blend, float) expected = isScene ? (Blend.Covers, 1f) : (Blend.Mixes, 0.2f);
                Assert.That((stage.Stage.Leader.Look.Blend, stage.Stage.Leader.Look.Alpha), Is.EqualTo(expected));
                Assert.That((stage.Guard.Look.Blend, stage.Guard.Look.Alpha), Is.EqualTo(expected));
                Assert.That((stage.Clerk.Look.Blend, stage.Clerk.Look.Alpha), Is.EqualTo((Blend.Mixes, 0.2f)));
            }
        }

        [Test]
        public void AFadeOfThePartyGoesOnWhenASceneBegins()
        {
            var stage = new EffectStage().Say("alphalerp=0,1,2,2");
            stage.Stage.Level.Companions[0] = stage.Clerk;
            stage.Stage.Write("scene", new ScriptText().Lasts(9f));
            stage.Play().Tick(5);
            stage.Stage.Play("scene");
            stage.Tick(5);
            Assert.That((stage.Clerk.Look.Blend, stage.Clerk.Look.Alpha), Is.EqualTo((Blend.Mixes, 0.5f)));
        }

        [Test]
        public void WhatTheFirstCommandsSayOfThePartyHolds()
        {
            var stage = new EffectStage().Say("linkent=PlayerChar0;alpha=.5,2").Play(isScene: true);
            Look look = stage.Stage.Leader.Look;
            Assert.That((look.Blend, look.Alpha), Is.EqualTo((Blend.Mixes, 0.5f)));
        }

        [Test]
        public void ThePartyIsLeftAsItIsWhenAnotherScriptTakesOver()
        {
            var stage = new EffectStage();
            stage.Stage.Write("before", new ScriptText().Lasts(1f)).Write("after", new ScriptText().Lasts(9f)).Enter();
            stage.Stage.Dialogs.Say("chainscripts before after");
            stage.Stage.Play("before");
            Look look = stage.Stage.Leader.Look;
            look.Blend = Blend.Mixes;
            look.Alpha = 0.2f;
            stage.Tick(15);
            Assert.That(stage.Stage.Scenes.CanSkip, Is.True);
            Assert.That((look.Blend, look.Alpha), Is.EqualTo((Blend.Mixes, 0.2f)));
        }
    }
}
