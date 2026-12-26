using NUnit.Framework;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>The voices, the faces and the smoke of scripts: all that only asks another part.</summary>
    public sealed class SceneFaceTests
    {
        [TestCase("playdialogue=talk/hello.scn", "speak talk/hello.scn by clerk")]
        [TestCase("playdialogue=hello.scn,0,9:2", "speak hello.scn by clerk and guard")]
        [TestCase("playdialogue=hello.scn,0,GUARD", "speak hello.scn by clerk and guard")]
        [TestCase("playdialogue=hello.scn,0,ghost", "speak hello.scn by clerk and nobody")]
        [TestCase("morphmod=3,5,0", "open 3 of clerk by 5 to 1; shut others than 3 of clerk by 5")]
        [TestCase("morphmod=3,.5,1", "shut 3 of clerk by 0.5 from 1; shut others than 3 of clerk by 0.5")]
        [TestCase("morphmod=3,5,2", "open 3 of clerk by 5 to 1; shut others than 3 of clerk by 5")]
        [TestCase("morphmod=3,5,5", "shut 3 of clerk by 5 from 1; shut others than 3 of clerk by 5")]
        [TestCase("morphmod=12,off,1", "clear 12 of clerk")]
        [TestCase("morphmodex=10,2,0,.4", "open 10 of clerk by 2 to 0.4")]
        [TestCase("morphmodex=10,2,1,.4", "shut 10 of clerk by 2 from 0.4")]
        [TestCase("np=101,0,hand_r,0,town/steam", "smoke town/steam out of hand_r of clerk as 101")]
        [TestCase("np=101,0,#12,0,steam", "smoke steam out of #12 of clerk as 101")]
        [TestCase("np=101,0,NULL,0,steam", "smoke steam out of the place of clerk as 101")]
        [TestCase("np=101,0,0,0,steam", "smoke steam out of the place of clerk as 101")]
        [TestCase("npkill", "no smoke 0 of clerk")]
        [TestCase("npkill=343", "no smoke 343 of clerk")]
        [TestCase("npff=343,5000", "hurry 343 of clerk by 5")]
        [TestCase("particles=hand_r,0012", "spray hand_r of clerk 0012")]
        [TestCase("particles=hand_r,END", "no spray hand_r of clerk")]
        [TestCase("envmap=1", "")]
        public void AnotherPartIsAsked(string order, string expected)
        {
            var stage = new EffectStage().Say(order).Play();
            Assert.That(stage.Heard(), Is.EqualTo(expected));
            Assert.That(stage.Stage.Log, Is.Empty);
        }

        /// <summary>The numbers in scripts are all below 1,000.</summary>
        [Test]
        public void APlumeWithoutANumberHasOneThatNoScriptUses()
        {
            const string BEFORE = "smoke steam out of the place of clerk as ";
            string heard = new EffectStage().Say("npsimple=steam").Play().Heard();
            Assert.That(heard, Does.StartWith(BEFORE));
            Assert.That(int.Parse(heard.Substring(BEFORE.Length)), Is.GreaterThan(1000));
        }

        [Test]
        public void NothingOfItWithoutSomebody()
        {
            var stage = new EffectStage().SayOfNobody(
                "playdialogue=hello.scn;morphmod=3,5,0;morphmodex=3,5,0,1;np=101,0,a,0,steam;npsimple=steam;npkill;"
                + "npff=1,1;particles=a,end;alpha=1,1;alphalerp=0,1,1,1;colorlerp=1,1,1,0,0,0,1;setglow=0,0;"
                + "glowlerp=1,1,1,1,1,1,0,0,1,0,1,0;scrolltex=1,1;procval=1;lighting=0,1,1,1;diffuse=0;lightsrc=1;"
                + "entquake=1,1,1;stickto=1,a,1,b;unstick=1;beam=a,1,b,1,1,1,1,1,1,1,100,1,1,0,0,0,0;"
                + "soundonce=a.wav;soundloop=b.wav");
            Assert.That(stage.Play().Tick(3).Heard(), Is.Empty);
            Assert.That(stage.Shown.Patches, Is.Empty);
        }

        [Test]
        public void SmokeStopsWhenAScriptGoesRound()
        {
            var stage = new EffectStage().Say("npsimple=steam", 1f).Play(loops: true).Tick(50);
            stage.Heard();
            stage.Tick(52);
            Assert.That(stage.Heard(), Is.EqualTo("no smoke 0 of clerk; no smoke 0 of guard"));
        }

        [Test]
        public void SmokeStopsBeforeWhatFollowsTheRound()
        {
            var stage = new EffectStage().Say("npsimple=steam", 1f).Write("round", 2f);
            stage.Stage.Enter();
            stage.Heard();
            string heard = null;
            stage.Stage.Scenes.Play(new SceneOrder("round")
            {
                IsAmbient = true, Loops = true, Then = () => heard ??= stage.Heard(),
            });
            stage.Tick(25);
            Assert.That(heard, Does.EndWith("no smoke 0 of clerk; no smoke 0 of guard"));
        }

        [Test]
        public void SmokeGoesOnWhenAScriptEnds()
        {
            var stage = new EffectStage().Say("npsimple=steam;particles=hand_r,0012").Play();
            stage.Heard();
            stage.Tick(110);
            Assert.That((stage.Scene.IsPlaying, stage.Heard()), Is.EqualTo((false, "")));
        }
    }
}
