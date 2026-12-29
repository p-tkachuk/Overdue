using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Scenes;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What comes over the whole view: flashes and quakes. And how somebody shakes alone.</summary>
    public sealed class SceneVeilTests
    {
        private static void IsVeil(EffectStage stage, float r, float g, float b, float a, float near = 0.003f) =>
            Assert.That(Vector4.Distance(stage.Shown.Veil, new Vector4(r, g, b, a)), Is.LessThan(near),
                stage.Shown.Veil.ToString());

        private static Vector3 OffAngles(EffectStage stage) =>
            stage.Shown.Eye.Angles - stage.Stage.Views[stage.Stage.Holds.Of(Things.View)].Angles;

        private static Vector3 OffPlace(EffectStage stage) =>
            stage.Shown.Eye.Place - stage.Stage.Views[stage.Stage.Holds.Of(Things.View)].Place;

        /// <summary>The most that something was off along each axis in a hundred frames.</summary>
        private static Vector3 Most(EffectStage stage, System.Func<Vector3> off)
        {
            Vector3 most = Vector3.Zero, least = Vector3.Zero;
            for (int frame = 0; frame < 100; frame++)
            {
                stage.Stage.Frame(0.01f);
                most = Vector3.Max(most, off());
                least = Vector3.Min(least, off());
            }

            SceneStage.AreNear(most, -least, 0.15f * (most - least).Length() + 0.0001f);
            return (most - least) / 2f;
        }

        [Test]
        public void AColourComesOverTheView()
        {
            var stage = new EffectStage().SayOfTheScene("flash=FF8000CC,2").Play().Tick(10);
            IsVeil(stage, 0.5f, 0.25f, 0f, 0.4f);
            stage.Stage.Frame(0f);
            IsVeil(stage, 0.5f, 0.25f, 0f, 0.4f);
            stage.Stage.Frame(0.05f);
            IsVeil(stage, 0.525f, 0.2635f, 0f, 0.42f);
            IsVeil(stage.Tick(12), 1f, 0.502f, 0f, 0.8f);
            IsVeil(stage.Tick(30), 1f, 0.502f, 0f, 0.8f);
        }

        [Test]
        public void ItGoesOnFromTheColourThatIsThere()
        {
            var stage = new EffectStage().SayOfTheScene("flash=000000ff,10")
                .SayOfTheScene("flash=FFFFFF00,2", 5f).Play();
            IsVeil(stage.Tick(60), 0.5f, 0.5f, 0.5f, 0.25f, 0.008f);
        }

        [TestCase("flash=00ff00ff,0", 0f, 1f, 0f, 1f)]
        [TestCase("flash=ff,0", 0f, 0f, 0f, 1f)]
        [TestCase("flash=FF00FF,0", 0f, 1f, 0f, 1f)]
        [TestCase("flash=000FFFFFF,0", 0f, 1f, 1f, 1f)]
        public void ItIsThereAtOnce(string order, float r, float g, float b, float a)
        {
            var stage = new EffectStage().SayOfTheScene(order).Play();
            stage.Stage.Frame(0f);
            IsVeil(stage, r, g, b, a);
        }

        [Test]
        public void TheScriptsEndLeavesIt()
        {
            var stage = new EffectStage().SayOfTheScene("flash=000000ff,2;flashstyle=1").Play();
            stage.Scene.Stop();
            IsVeil(stage.Tick(10), 0f, 0f, 0f, 0.5f);
            IsVeil(stage.Tick(20), 0f, 0f, 0f, 1f);
            Assert.That(stage.Shown.IsVeilAdded, Is.True);
        }

        [Test]
        public void ADialogsFlashIsOfTheSameVeil()
        {
            var stage = new EffectStage().SayOfTheScene("flash=000000ff,0").Play();
            stage.Stage.Dialogs.Say("flashscreenf 1 .5 0 0 2");
            IsVeil(stage.Tick(10), 0.5f, 0.25f, 0f, 0.5f);
        }

        [Test]
        public void BlackBarsGrowOverTheLevelAndStay()
        {
            EffectStage stage = new EffectStage().Play();
            stage.Stage.Dialogs.Say("letterbox 20 100 2000");
            Assert.That(stage.Tick(10).Shown.BarHeight, Is.EqualTo(60f).Within(0.5f));
            Assert.That(stage.Tick(30).Shown.BarHeight, Is.EqualTo(100f));
            stage.Stage.Dialogs.Say("letterbox 7 8");
            Assert.That(stage.Tick().Shown.BarHeight, Is.EqualTo(100f));
            stage.Stage.Dialogs.Say("letterbox 0");
            Assert.That(stage.Tick().Shown.BarHeight, Is.EqualTo(0f));
        }

        [Test]
        public void BlackBarsAreStillThereInTheNextLevel()
        {
            EffectStage stage = new EffectStage().Play();
            stage.Stage.Dialogs.Say("letterbox 100");
            stage.Stage.Enter();
            Assert.That(stage.Tick().Shown.BarHeight, Is.EqualTo(100f));
        }

        [Test]
        public void TheVeilIsAddedUntilItIsSaidOtherwise()
        {
            var stage = new EffectStage().SayOfTheScene("flashstyle=1").Play().Tick(3);
            Assert.That(stage.Shown.IsVeilAdded, Is.True);
            stage.Stage.Change();
            Assert.That(stage.Tick().Shown.IsVeilAdded, Is.True);
            stage = new EffectStage().SayOfTheScene("flashstyle=1").SayOfTheScene("flashstyle=0", 1f).Play().Tick(12);
            Assert.That(stage.Shown.IsVeilAdded, Is.False);
        }

        [Test]
        public void ANewLevelIsClearAndStill()
        {
            var stage = new EffectStage().SayOfTheScene("flash=000000ff,1;equake=0,2,2,2,2,2,2").Play().Tick(5);
            Assert.That(stage.Shown.WaterSwell, Is.GreaterThan(0f));
            stage.Stage.Change();
            stage.Tick(9);
            Assert.That(stage.Shown.Veil, Is.EqualTo(Vector4.Zero));
            Assert.That((stage.Shown.WaterSwell, OffAngles(stage), OffPlace(stage)),
                Is.EqualTo((0f, Vector3.Zero, Vector3.Zero)));
        }

        [Test]
        public void TheViewShakes()
        {
            var stage = new EffectStage().SayOfTheScene("equake=0,1,2,3,0,0,0").Play();
            SceneStage.AreNear(Most(stage, () => OffAngles(stage)), new Vector3(1f, 2f, 3f), 0.4f);
            Assert.That(OffPlace(stage), Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Shown.WaterSwell, Is.GreaterThan(0f));
            Eye before = stage.Shown.Eye;
            stage.Stage.Frame(0f);
            Assert.That(stage.Shown.Eye, Is.EqualTo(before));
        }

        /// <summary>The player looks along 30 degrees, and the camera of the script along the Y axis.</summary>
        [TestCase(false, 8.66f, 5f)]
        [TestCase(true, 0f, 10f)]
        public void ItShakesAlongTheCamerasDirections(bool isScene, float alongX, float alongY)
        {
            var script = new ScriptText().Stands(0, Vector3.Zero).Stands(1, new Vector3(0f, 500f, 0f)).LooksAt(0, 1)
                .Camera((0f, 0)).Orders((0f, "equake=0,0,0,0,10,0,0")).Lasts(20f);
            var stage = new EffectStage();
            stage.Stage.Write("quake", script).Enter();
            stage.Stage.Views[Holder.Walking] = new Eye(Vector3.Zero, new Vector3(0f, 30f, 0f), 90f);
            stage.Stage.Scenes.Play(new SceneOrder("quake") { IsAmbient = !isScene });
            SceneStage.AreNear(Most(stage, () => OffPlace(stage)), new Vector3(alongX, alongY, 0f), 1f);
        }

        [Test]
        public void ItStopsWhenAnyScriptEndsAndTheWaterGoesOn()
        {
            foreach (bool isStopped in new[] { false, true })
            {
                var stage = new EffectStage().SayOfTheScene("equake=0,3,3,3,3,3,3");
                stage.Stage.Write("second", new ScriptText().Lasts(1f));
                stage.Play();
                IScene second = stage.Stage.PlayBeside("second");
                Assert.That(OffAngles(stage.Tick(5)), Is.Not.EqualTo(Vector3.Zero));
                if (isStopped)
                {
                    second.Stop();
                }

                stage.Tick(isStopped ? 1 : 8);
                Assert.That((second.IsPlaying, stage.Scene.IsPlaying), Is.EqualTo((false, true)));
                Assert.That((OffAngles(stage), OffPlace(stage)), Is.EqualTo((Vector3.Zero, Vector3.Zero)));
                Assert.That(stage.Shown.WaterSwell, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void ItGoesOnWhenAScriptGoesRoundOrHandsOver()
        {
            foreach (bool loops in new[] { false, true })
            {
                var stage = new EffectStage();
                stage.Stage.Write("once", new ScriptText().Orders((0.5f, "equake=0,3,3,3,3,3,3")).Lasts(1f));
                stage.Stage.Write("second", new ScriptText().Lasts(5f)).Enter();
                stage.Stage.Dialogs.Say("chainscripts once second");
                stage.Stage.Scenes.Play(new SceneOrder("once") { IsAmbient = true, Loops = loops });
                stage.Tick(13);
                Assert.That(OffAngles(stage), Is.Not.EqualTo(Vector3.Zero), loops.ToString());
            }
        }

        [Test]
        public void ItShakesOnWhileTheViewGoesBack()
        {
            var stage = new EffectStage();
            stage.Stage.Write("shaken", new ScriptText().Orders((0.5f, "equake=0,3,3,3,3,3,3")).Lasts(1f)).Enter();
            IScene scene = stage.Stage.Scenes.Play(new SceneOrder("shaken") { GlidesBack = true });
            stage.Tick(12);
            Assert.That(scene.IsPlaying, Is.True);
            Assert.That(OffAngles(stage), Is.Not.EqualTo(Vector3.Zero));
            stage.Tick(100);
            Assert.That(scene.IsPlaying, Is.False);
            Assert.That(OffAngles(stage), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void SixZerosCalmTheWaterToo()
        {
            var stage = new EffectStage().SayOfTheScene("equake=0,3,3,3,3,3,3")
                .SayOfTheScene("equake=0,0,0,0,0,0,0", 1f).Play();
            stage.Tick(9);
            float swell = stage.Shown.WaterSwell;
            stage.Tick(2);
            Assert.That(OffAngles(stage), Is.EqualTo(Vector3.Zero));
            stage.Tick(200);
            Assert.That((swell > 0f, stage.Shown.WaterSwell), Is.EqualTo((true, 0f)));
        }

        [Test]
        public void SomebodyShakes()
        {
            var stage = new EffectStage().Say("entquake=1,0,3").Say("entquake=0,0,0", 5f);
            Entity clerk = stage.Clerk;
            clerk.Look.Offset = new Vector3(0f, 0f, 20f);
            stage.Play();
            Vector3 most = Most(stage, () => clerk.Look.Offset - Vector3.UnitZ * 20f);
            SceneStage.AreNear(most, new Vector3(1f, 0f, 3f), 0.3f);
            Assert.That(new HashSet<float>(Enumerable.Range(0, 10).Select(_ => stage.Tick().Clerk.Look.Offset.X)),
                Has.Count.GreaterThan(5));
            Vector3 before = clerk.Look.Offset;
            stage.Stage.Frame(0f);
            Assert.That((clerk.Look.Offset, clerk.Place), Is.EqualTo((before, EffectStage.HERE)));
            stage.Tick(40);
            Assert.That(clerk.Look.Offset, Is.EqualTo(new Vector3(0f, 0f, 20f)));
        }

        [Test]
        public void EachAxisHasAChanceOfItsOwn()
        {
            var stage = new EffectStage().Say("entquake=1,1,1").Play();
            int alike = Enumerable.Range(0, 20).Select(_ => stage.Tick().Clerk.Look.Offset).Count(off =>
                System.Math.Abs(off.X - off.Y) < 0.001f || System.Math.Abs(off.Y - off.Z) < 0.001f
                || System.Math.Abs(off.X - off.Z) < 0.001f);
            Assert.That(alike, Is.LessThan(3));
        }

        [Test]
        public void HeShakesOnAfterTheScriptAndNotTwice()
        {
            var stage = new EffectStage().Say("entquake=9,9,9").Say("entquake=1,1,1", 0.5f).Play().Tick(8);
            stage.Scene.Stop();
            Vector3 most = Most(stage, () => stage.Clerk.Look.Offset);
            Assert.That(most.Length(), Is.InRange(1f, 1.75f));
        }
    }
}
