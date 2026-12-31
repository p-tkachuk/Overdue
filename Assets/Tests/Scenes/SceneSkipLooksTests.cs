using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What is heard and seen for a moment in a scene that the player skips, and nonsense in one.</summary>
    public sealed class SceneSkipLooksTests
    {
        private static string HeardOfSkipped(EffectStage stage, int ticks = 3)
        {
            stage.Play(isScene: true).Tick(ticks);
            stage.Heard();
            stage.Stage.Scenes.Skip();
            Assert.That(stage.Scene.IsPlaying, Is.False);
            stage.Tick();
            return stage.Heard();
        }

        [Test]
        public void NothingThatIsHeardOrSeenOnceBegins()
        {
            var stage = new EffectStage().Say(
                    "soundonce=a.wav,1,1;soundonce=a.wav,1,0;soundpain;sounddeath;playdialogue=b.scn;np=1,0,0,0,c;"
                    + "npsimple=d;beam=0,2,0,1,0,0,1,1,0,0,9000,4,4,0,0,0,0", 1f)
                .SayOfTheScene("soundcenter=e.wav;equake=0,2,2,2,2,2,2", 1f).SayOfNobody("soundonce=a.wav", 1f);
            Assert.That(HeardOfSkipped(stage), Is.Empty);
            Assert.That(stage.Shown.Patches, Is.Empty);
            Assert.That(stage.Shown.WaterSwell, Is.EqualTo(0f));
        }

        [Test]
        public void EverythingElseHappens()
        {
            var stage = new EffectStage().Say(
                    "soundloop=a.wav,1,1;soundfade=1,1,0,500;npkill=3;morphmodex=3,2,0,1;alpha=.5,2;lighting=0,1,1,1;"
                    + "diffuse=255,1,2,3;scrolltex=1,1;particles=a,1", 1f)
                .SayOfTheScene("soundcenterloop=b.wav,1;masterfade=0,0;pauselevelmusic;flashstyle=1", 1f);
            Assert.That(HeardOfSkipped(stage), Is.EqualTo(
                "loop a.wav by clerk on 1 loud 0.5 reach 1.5; fade a.wav 1 to 0 in 0.5; no smoke 3 of clerk; "
                + "open 3 of clerk by 2 to 1; spray a of clerk 1; loop b.wav everywhere loud 1; dim 0 in 0; "
                + "music pauses"));
            Assert.That((stage.Clerk.Look.Alpha, stage.Clerk.Look.Drift), Is.EqualTo((0.5f, Vector2.One)));
            Assert.That(stage.Shown.IsVeilAdded, Is.True);
        }

        [Test]
        public void WhatGoesOverIsAtItsEnd()
        {
            var stage = new EffectStage()
                .Say("alphalerp=0,.6,9,2").Say("glowlerp=1,1,1,1,1,1,50,50,1,0,9,1;colorlerp=1,1,1,1,0,0,9", 1f)
                .SayOfGuard("alphalerp=1,.2,9,1", 9f).SayOfTheScene("flash=000000ff,9", 9f);
            stage.Play(isScene: true).Tick(20);
            stage.Stage.Scenes.Skip();
            stage.Stage.Frame(0.01f);
            Assert.That((stage.Clerk.Look.Alpha, stage.Clerk.Look.Blend), Is.EqualTo((0.6f, Blend.Mixes)));
            Assert.That(stage.Guard.Look.Alpha, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(stage.Guard.Look.Blend, Is.EqualTo(Blend.Adds));
            Assert.That((stage.Clerk.Look.Glow, stage.Stage.Level.Lights.Glows.Count), Is.EqualTo((0f, 0)));
            Assert.That(stage.Shown.Veil, Is.EqualTo(new Vector4(0f, 0f, 0f, 1f)));
        }

        [Test]
        public void AVeilThatWasGoingOverIsAtItsEnd()
        {
            var stage = new EffectStage().SayOfTheScene("flash=0000ffff,9").Play(isScene: true).Tick(20);
            stage.Stage.Scenes.Skip();
            stage.Tick();
            Assert.That(stage.Shown.Veil, Is.EqualTo(new Vector4(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void WhatIsHeardOnceEnds()
        {
            var stage = new EffectStage()
                .Say("soundonce=a.wav,1,1;soundonce=b.wav,1,0;playdialogue=c.scn;soundloop=d.wav,2,1;soundpain")
                .Say("soundonce=e.wav,3,1").SayOfTheScene("soundcenter=f.wav;soundcenterloop=g.wav,1");
            string heard = HeardOfSkipped(stage);
            Assert.That(heard.Split("; "), Is.EquivalentTo(
                new[] { "end a.wav", "end battle/clerk/clerk_pain.wav", "end voice 1", "end e.wav", "end f.wav" }));
            Assert.That(stage.Tick(5).Kit.Sounds.On, Is.EqualTo("d.wav g.wav"));
        }

        [Test]
        public void ItEndsWhatTheScriptBeforeItBeganToo()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;playdialogue=b.scn").Write("before", 1f);
            stage.Stage.Write("after", new ScriptText().Lasts(9f)).Enter();
            stage.Stage.Dialogs.Say("chainscripts before after");
            stage.Stage.Play("before");
            stage.Tick(15).Heard();
            Assert.That(stage.Stage.Scenes.CanSkip, Is.True);
            stage.Stage.Scenes.Skip();
            Assert.That(stage.Heard().Split("; "), Is.EquivalentTo(new[] { "end a.wav", "end voice 1" }));
        }

        [Test]
        public void ALoopThatWaitsStillBegins()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;soundonce=b.wav,1,0")
                .SayOfGuard("soundonce=c.wav,1,1;soundloop=d.wav,1,0").Play(isScene: true).Tick(3);
            stage.Stage.Scenes.Skip();
            Assert.That(stage.Tick(3).Kit.Sounds.On, Is.EqualTo("d.wav"));
        }

        [Test]
        public void WhatTheNextScriptBeginsWithIsSkippedToo()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;npsimple=b;playdialogue=c.scn")
                .SayOfTheScene("equake=0,2,2,2,2,2,2;flash=000000ff,9").Write("after");
            stage.Stage.Write("before", new ScriptText().Lasts(9f)).Enter();
            stage.Stage.Dialogs.Say("chainscripts before after");
            stage.Stage.Play("before");
            stage.Tick(2).Heard();
            stage.Stage.Scenes.Skip();
            stage.Tick();
            Assert.That((stage.Heard(), stage.Shown.WaterSwell), Is.EqualTo(("", 0f)));
            Assert.That(stage.Shown.Veil.W, Is.EqualTo(1f));
        }

        [Test]
        public void WhatAnotherScriptBeganGoesOn()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;playdialogue=b.scn").Write("beside");
            stage.Stage.Write("first", new ScriptText().Lasts(9f)).Enter().PlayBeside("beside");
            stage.Tick().Heard();
            stage.Stage.Play("first");
            stage.Tick();
            stage.Stage.Scenes.Skip();
            Assert.That((stage.Heard(), stage.Kit.Sounds.On), Is.EqualTo(("", "a.wav")));
        }

        [Test]
        public void ASoundThatDoesNotBeginEndsWhatIsOnItsChannel()
        {
            var stage = new EffectStage().Say("soundloop=hum.wav,2,1;soundloop=low.wav,1,1")
                .Say("soundonce=a.wav,2,1;soundonce=a.wav,1,0", 1f);
            Assert.That(HeardOfSkipped(stage), Is.EqualTo("end hum.wav; let end low.wav"));
        }

        [Test]
        public void SixZerosCalmTheWaterInASkippedScene()
        {
            var stage = new EffectStage()
                .SayOfTheScene("equake=0,2,2,2,2,2,2").SayOfTheScene("equake=0,0,0,0,0,0,0", 5f);
            HeardOfSkipped(stage);
            Assert.That(stage.Tick(200).Shown.WaterSwell, Is.EqualTo(0f));
        }

        [Test]
        public void AScriptWithNonsenseHarmsNobody()
        {
            var stage = new EffectStage().Say(
                    "soundonce=;soundonce=a.wav,x,1,x,x;soundfade=x,x,x,x;playdialogue=;morphmod=x,x,x;alpha=x,x;"
                    + "alphalerp=x,x,x,x;colorlerp=x,x,x,x,x,x,x;glowlerp=x,x,x,x,x,x,x,x,x,x,x,x;setglow=x,x;"
                    + "lighting=x,x,x;diffuse=x;diffuse=9;lightsrc=x;scrolltex=x,x;procval=x;entquake=x,x,x;"
                    + "np=x,x,x,x,x;npkill=x;npff=x,x;particles=x,x;stickto=x,x,x,x;stickto=x,x,2,x;unstick=x;"
                    + "beam=x,x,x,x,x,x,x,x,x,x,x,x,x,x,x,x,x;beam=0,2,0,1,1,1,1,1,1,1,-5,-5,-5,-5,-5,-5,-5", 0.1f)
                .SayOfTheScene("flash=zz,x;flash=00000000000000000000000000000000ff,x;flashstyle=x;"
                    + "equake=x,x,x,x,x,x,x;masterfade=x,x;setambientcolor=x,x,x;setambientdir=x,x,x", 0.1f);
            Assert.DoesNotThrow(() => stage.Play().Tick(5));
        }

        [Test]
        public void SomeCommandsAreStillUnknown()
        {
            var stage = new EffectStage().Say("linkbattle=1,2;radius_attack=1,2").SayOfTheScene("displaydamage").Play();
            foreach (string name in new[] { "linkbattle", "radius_attack", "displaydamage" })
            {
                Assert.That(stage.Stage.Log.Count(line => line.Contains(name)), Is.GreaterThan(0), name);
            }
        }
    }
}
