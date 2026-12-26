using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>How somebody is lit, and the lamps that shine on him.</summary>
    public sealed class SceneLampTests
    {
        private static readonly Vector3 GREY = new Vector3(0.4f, 0.4f, 0.4f);
        private static readonly Lamp SUN = new Lamp(new Vector3(1f, 1f, 0.5f), new Vector3(7f, 7f, 7f));

        /// <summary>The level has a lamp, and the clerk and the guard are of a kind that it shines on.</summary>
        private static EffectStage Lit()
        {
            var stage = new EffectStage();
            stage.Stage.Level.Lamp = SUN;
            foreach (Entity one in new[] { stage.Clerk, stage.Guard })
            {
                one.Kind = new EntityKind(one.Words["classname"], Nature.Character, one.Look.Model, hasLamp: true);
                one.Look.Lighting = new Lighting(3, GREY, SUN);
            }

            return stage;
        }

        private static Lighting Lit(string order) => EffectStage.LitBy(Lit().Say(order, 0.1f).Play().Tick().Clerk);

        [TestCase("lighting=2,1,1,1", 2, 0.4f)]
        [TestCase("lighting=0,1,1", Lighting.BY_MAP, 0.4f)]
        [TestCase("lighting=0,.7,.7,.7", Lighting.BY_COLOR, 0.7f)]
        [TestCase("lighting=0,0,0,0", Lighting.BY_MAP, 0f)]
        public void HeIsLitAnotherWay(string order, int number, float color)
        {
            Lighting lighting = Lit(order);
            Assert.That(
                (lighting.Number, lighting.Color, lighting.Lamp), Is.EqualTo((number, Vector3.One * color, SUN)));
        }

        [Test]
        public void HeGetsALampOfHisOwnAndLosesIt()
        {
            Lighting lighting = Lit("diffuse=4227327,10,-20,30");
            SceneStage.AreNear(lighting.Lamp.Color, new Vector3(255f, 128f, 64f) / 255f, 0.001f);
            Assert.That(lighting.Lamp.Direction, Is.EqualTo(new Vector3(10f, -20f, 30f)));
            Assert.That((lighting.Number, lighting.Color), Is.EqualTo((3, GREY)));
            Assert.That(Lit("diffuse=255,1,1,1;diffuse=0").Lamp, Is.SameAs(SUN));
        }

        [Test]
        public void WhoHasNoneOfTheLevelsLosesItToo()
        {
            var stage = Lit().Say("diffuse=255,1,1,1").Say("diffuse=0", 1f);
            stage.Clerk.Kind = new EntityKind("clerk", Nature.Character);
            Assert.That(EffectStage.LitBy(stage.Play().Tick().Clerk).Lamp, Is.Not.Null);
            Assert.That(EffectStage.LitBy(stage.Tick(20).Clerk).Lamp, Is.Null);
        }

        [Test]
        public void SomebodyElseIsHisLamp()
        {
            var stage = Lit().Say("lightsrc=2", 0.1f);
            stage.Guard.Look.Lighting = new Lighting(0, new Vector3(1f, 0.5f, 0f), SUN);
            stage.Guard.Look.Scale = new Vector3(3f, 1f, 1f);
            stage.Play().Tick();
            Lamp lamp = EffectStage.LitBy(stage.Clerk).Lamp;
            Assert.That(lamp.Color, Is.EqualTo(new Vector3(3f, 1.5f, 0f)));
            Assert.That(lamp.Direction, Is.EqualTo(new Vector3(300f, 0f, 0f)));
            Assert.That(EffectStage.LitBy(stage.Tick().Clerk).Lamp, Is.SameAs(lamp));

            stage.Guard.MoveTo(EffectStage.THERE + Vector3.UnitZ * 20f, Vector3.Zero);
            stage.Stage.Frame(0.05f);
            SceneStage.AreNear(EffectStage.LitBy(stage.Clerk).Lamp.Direction, new Vector3(300f, 0f, 10f), 0.01f);
            stage.Stage.Level.Remove(stage.Guard);
            Assert.That(EffectStage.LitBy(stage.Tick().Clerk).Lamp, Is.SameAs(SUN));
        }

        [Test]
        public void ALampOfAColourTakesThePlaceOfSomebody()
        {
            var stage = Lit().Say("lightsrc=2", 0.1f).Say("diffuse=255,1,2,3", 1f).Play().Tick(15);
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp.Direction, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void SomebodyIsNotHisLampAnyMoreWhenTheScriptIsOver()
        {
            var stage = Lit().Say("lightsrc=2", 0.1f).Play().Tick(3);
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp.Color, Is.EqualTo(GREY));
            stage.Scene.Stop();
            Assert.That(EffectStage.LitBy(stage.Tick(2).Clerk).Lamp, Is.SameAs(SUN));
        }

        [TestCase("lightsrc=1")]
        [TestCase("lightsrc=3")]
        [TestCase("lightsrc=0")]
        public void NobodyIsHisLamp(string order)
        {
            Assert.That(Lit(order).Lamp, Is.SameAs(SUN));
        }

        [Test]
        public void TheWorldGetsAnotherLamp()
        {
            var stage = Lit().SayOfTheScene("setambientcolor=.1,.2,.3").SayOfTheScene("setambientdir=40,50,60", 1f);
            stage.Guard.Kind = new EntityKind("guard", Nature.Character);
            stage.Play().Tick();
            Lamp first = stage.Stage.Level.Lamp;
            Assert.That((first.Color, first.Direction), Is.EqualTo((new Vector3(0.1f, 0.2f, 0.3f), SUN.Direction)));
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp, Is.SameAs(first));
            Lamp second = stage.Tick(10).Stage.Level.Lamp;
            Assert.That((second.Color, second.Direction), Is.EqualTo((first.Color, new Vector3(50f, 40f, 60f))));
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp, Is.SameAs(second));
            Assert.That(EffectStage.LitBy(stage.Clerk).Color, Is.EqualTo(GREY));
            Assert.That(EffectStage.LitBy(stage.Guard).Lamp, Is.SameAs(SUN));
        }

        [Test]
        public void ALampOfHisOwnStaysWhenTheWorldGetsAnother()
        {
            var stage = Lit().Say("diffuse=255,1,2,3").SayOfTheScene("setambientcolor=.1,.2,.3", 1f).Play().Tick(20);
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp.Direction, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(EffectStage.LitBy(stage.Guard).Lamp, Is.SameAs(stage.Stage.Level.Lamp));
        }

        [Test]
        public void HeGetsBackHowHeWasLit()
        {
            var stage = Lit().Say("lighting=0,1,1,1;diffuse=255,1,2,3").Say("unlink", 1f).Play().Tick(11);
            Lighting lighting = EffectStage.LitBy(stage.Clerk);
            Assert.That((lighting.Number, lighting.Color, lighting.Lamp), Is.EqualTo((3, GREY, SUN)));
        }

        [Test]
        public void HeGetsBackTheLampThatTheLevelHasNow()
        {
            var stage = Lit().Say("diffuse=255,1,2,3").SayOfTheScene("setambientcolor=.1,.2,.3", 1f).Play().Tick(12);
            stage.Scene.Stop();
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp, Is.SameAs(stage.Stage.Level.Lamp).And.Not.SameAs(SUN));
            stage.Stage.Dialogs.Say("playambient first");
            Assert.That(EffectStage.LitBy(stage.Tick(2).Clerk).Lamp.Direction, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        /// <summary>The level gets its first lamp while the script has them.</summary>
        [Test]
        public void WhoIsLitByNoLampGetsNoneBack()
        {
            var stage = new EffectStage().SayOfTheScene("setambientcolor=.1,.2,.3");
            stage.Clerk.Kind = new EntityKind("clerk", Nature.Character);
            stage.Guard.Kind = new EntityKind("guard", Nature.Character, stage.Guard.Look.Model, hasLamp: true);
            stage.Play().Tick(2);
            stage.Scene.Stop();
            Assert.That(EffectStage.LitBy(stage.Clerk).Lamp, Is.Null);
            Assert.That(EffectStage.LitBy(stage.Guard).Lamp, Is.Not.Null.And.SameAs(stage.Stage.Level.Lamp));
        }

        [Test]
        public void NothingElseOfHisLookIsGivenBack()
        {
            var stage = Lit().Say("alpha=.5,2;scrolltex=1,2;procval=255").Play().Tick();
            stage.Scene.Stop();
            Look look = stage.Tick(2).Clerk.Look;
            Assert.That(
                (look.Alpha, look.Blend, look.Drift, look.SquareColor),
                Is.EqualTo((0.5f, Blend.Mixes, new Vector2(1f, 2f), Vector3.UnitX)));
        }
    }
}
