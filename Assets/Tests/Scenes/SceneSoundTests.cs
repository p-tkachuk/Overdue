using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The sounds of scripts.</summary>
    public sealed class SceneSoundTests
    {
        private static string Ask(string order) => new EffectStage().Say(order).Play().Heard();

        [TestCase("soundonce=bang.wav,2,1,.25,.75", "once bang.wav by clerk on 2 loud 0.25 reach 0.75")]
        [TestCase("soundonce=bang.wav", "once bang.wav by clerk on 1 loud 0.5 reach 1.5")]
        [TestCase("soundloop=hum.wav,4,1,1,4", "loop hum.wav by clerk on 4 loud 1 reach 4")]
        [TestCase("soundonce=bang.wav,7,1,1.5,5", "once bang.wav by clerk on 1 loud 0.5 reach 1")]
        [TestCase("soundonce=bang.wav,0,1,-1,-1", "once bang.wav by clerk on 1 loud 0.5 reach 1")]
        [TestCase("soundloop=hum.wav,2,1,0,0", "loop hum.wav by clerk on 2 loud 0.5 reach 0")]
        [TestCase("soundpain", "once battle/clerk/clerk_pain.wav by clerk on 0 loud 0.5 reach 1")]
        [TestCase("sounddeath", "once battle/clerk/clerk_death.wav by clerk on 0 loud 0.5 reach 1")]
        public void HeIsHeard(string order, string expected)
        {
            Assert.That(Ask(order), Is.EqualTo(expected));
        }

        [Test]
        public void ThePainOfOneOfThePartyIsThatOfHimFighting()
        {
            var stage = new EffectStage().Say("linkent=PlayerChar0;soundpain");
            Assert.That(
                stage.Play().Heard(), Is.EqualTo("once battle/character_first_com/character_first_com_pain.wav "
                    + "by character_first on 0 loud 0.5 reach 1"));
        }

        [Test]
        public void ACryIsHeardBesideHisChannelsAndEndsOnlyTheCryBeforeIt()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;soundonce=b.wav,1,0;soundpain")
                .Say("sounddeath", 0.1f).Play();
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("a.wav battle/clerk/clerk_pain.wav"));
            stage.Tick(2);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("a.wav battle/clerk/clerk_death.wav"));
            stage.Kit.Sounds.RunOut("a.wav");
            stage.Tick(2);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("battle/clerk/clerk_death.wav b.wav"), "it still waited");
        }

        [Test]
        public void WithoutSomebodyNothingIsHeard()
        {
            var stage = new EffectStage().SayOfNobody(
                "soundonce=bang.wav,2,1,.25,.75;soundloop=hum.wav,2,0;soundclear=2;soundpain;soundfade=2,0,1,100");
            Assert.That(stage.Play().Tick(3).Heard(), Is.Empty);
        }

        [TestCase("soundcenter=song.wav", "once song.wav everywhere loud 1")]
        [TestCase("soundcenter=song.wav,.5", "once song.wav everywhere loud 0.5")]
        [TestCase("soundcenterloop=song.wav,.5", "loop song.wav everywhere loud 0.5")]
        [TestCase("soundcenterstop=song.wav", "end all song.wav")]
        [TestCase("masterfade=0,2000", "dim 0 in 2")]
        [TestCase("masterfade=63.5,500", "dim 0.5 in 0.5")]
        [TestCase("pauselevelmusic", "music pauses")]
        [TestCase("resumelevelmusic", "music goes on")]
        public void ItIsHeardEverywhere(string order, string expected)
        {
            Assert.That(new EffectStage().SayOfTheScene(order).Play().Heard(), Is.EqualTo(expected));
        }

        [Test]
        public void HisOtherSoundsAreLeftAlone()
        {
            var stage = new EffectStage().Say("soundfade=0,1,0,100;soundpitch=0,1,2,100;soundclear=0").Play();
            stage.Kit.Sounds.Play(new SoundCue("steps.wav", stage.Clerk, 1f, 1f));
            stage.Heard();
            stage.Stage.PlayBeside(EffectStage.NAME);
            Assert.That(stage.Heard(), Is.Empty);
        }

        [Test]
        public void SoundsGoSofterAndHigher()
        {
            var stage = new EffectStage().Say("soundloop=hum.wav,3,1")
                .Say("soundfade=3,1,.5,1500;soundpitch=3,1,2,500;soundfade=1,1,0,100", 0.1f)
                .SayOfTheScene("soundcenterfade=hum.wav,1,0,3000");
            stage.Play().Heard();
            stage.Tick();
            Assert.That(stage.Heard(), Is.EqualTo("fade hum.wav 1 to 0.5 in 1.5; bend hum.wav 1 to 2 in 0.5"));
            stage = new EffectStage().SayOfTheScene("soundcenter=song.wav;soundcenterfade=song.wav,1,0,3000").Play();
            Assert.That(
                stage.Heard(), Is.EqualTo("once song.wav everywhere loud 1; fade song.wav 1 to 0 in 3"));
        }

        [TestCase("soundclear", "end one.wav")]
        [TestCase("soundclear=2", "end two.wav")]
        [TestCase("soundclear=0", "")]
        [TestCase("soundclear=3", "")]
        public void ASoundIsEnded(string order, string expected)
        {
            var stage = new EffectStage().Say("soundonce=one.wav,1,1;soundonce=two.wav,2,1").Say(order, 0.1f).Play();
            stage.Heard();
            Assert.That(stage.Tick().Heard(), Is.EqualTo(expected));
        }

        [TestCase("soundloop=run.wav,1,0", "loop run.wav by clerk on 1 loud 0.5 reach 1.5")]
        [TestCase("soundonce=run.wav", "once run.wav by clerk on 1 loud 0.5 reach 1.5")]
        [TestCase("soundonce=run.wav,1,.7", "once run.wav by clerk on 1 loud 0.5 reach 1.5")]
        public void ASoundWaitsForTheOneBeforeIt(string order, string expected)
        {
            var stage = new EffectStage().Say("soundonce=start.wav,1,1").Say(order, 0.1f).Play();
            stage.Heard();
            Assert.That(stage.Tick(5).Heard(), Is.Empty);
            stage.Kit.Sounds.RunOut("start.wav");
            Assert.That(stage.Tick(2).Heard(), Is.EqualTo(expected));
        }

        [Test]
        public void ItWaitsForNobodyOnAnotherChannel()
        {
            var stage = new EffectStage().Say("soundonce=start.wav,1,1;soundonce=run.wav,2,0").Play();
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("start.wav run.wav"));
        }

        [Test]
        public void ItBeginsAtOnceWhenItIsToldTo()
        {
            var stage = new EffectStage().Say("soundonce=start.wav,1,1;soundonce=run.wav,1,2").Play();
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("run.wav"));
        }

        // The game leaves out one that comes while another waits already.
        [Test]
        public void OnlyOneWaitsBehindAnother()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;soundonce=b.wav,1,0;soundonce=c.wav,1,0").Play();
            stage.Tick();
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("a.wav"));
            stage.Kit.Sounds.RunOut("a.wav");
            stage.Tick(2);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("b.wav"));
            stage.Kit.Sounds.RunOut("b.wav");
            stage.Tick(2);
            Assert.That(stage.Kit.Sounds.On, Is.Empty);
        }

        // Nothing is kept for him: each takes the place of the one before, as nobody hears that.
        [Test]
        public void BehindAShutPassageOnlyTheLastIsLeft()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1;soundonce=b.wav,1,0;soundonce=c.wav,1,0");
            stage.Kit.Sounds.AreShutOff = true;
            stage.Play().Tick(3);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("c.wav"));
        }

        [Test]
        public void ClearingOneChannelEndsWhatNobodyHasHeardOnTheOthers()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,2,1").Say("soundclear=1", 0.2f);
            stage.Kit.Sounds.AreShutOff = true;
            stage.Play().Tick(4);
            Assert.That(stage.Kit.Sounds.On, Is.Empty);
        }

        [Test]
        public void ClearingOneChannelLeavesWhatIsHeardOnTheOthers()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,2,1").Say("soundclear=1", 0.2f).Play().Tick(4);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("a.wav"));
        }

        // It goes through to its end once more, and the other begins then.
        [Test]
        public void ALoopMakesWayAtItsEndForOneThatWaits()
        {
            var stage = new EffectStage().Say("soundloop=hum.wav,1,1;soundonce=stop.wav,1,0").Play().Tick();
            Assert.That(stage.Heard(), Does.Contain("let end hum.wav"));
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("hum.wav"));
            stage.Kit.Sounds.RunOut("hum.wav");
            stage.Tick(2);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("stop.wav"));
        }

        /// <summary>Whoever ends it first has it begin anew.</summary>
        [Test]
        public void ALoopThatPlaysAlreadyGoesOn()
        {
            var stage = new EffectStage().Say("soundloop=hum.wav,1,1").Say("soundloop=hum.wav,1,1", 0.1f)
                .Say("soundloop=hum.wav,1,0", 0.2f).Play();
            Assert.That(stage.Tick(4).Heard(), Does.Not.Contain("end"));
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("hum.wav"));
        }

        [TestCase("soundclear=1", "")]
        [TestCase("soundonce=other.wav,1,1", "other.wav")]
        public void WhatWaitsIsForgottenWhenItsChannelIsCleared(string order, string expected)
        {
            var stage = new EffectStage()
                .Say("soundonce=start.wav,1,1;soundonce=run.wav,1,0").Say(order, 0.1f).Play().Tick(3);
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo(expected));
            stage.Kit.Sounds.RunOut("other.wav");
            Assert.That(stage.Tick(3).Kit.Sounds.On, Is.Empty);
        }

        [Test]
        public void WhatWaitsBeginsAfterTheScriptToo()
        {
            var stage = new EffectStage().Say("soundonce=start.wav,1,1;soundloop=run.wav,1,0").Play();
            stage.Scene.Stop();
            Assert.That(stage.Kit.Sounds.On, Is.EqualTo("start.wav"));
            stage.Kit.Sounds.RunOut("start.wav");
            Assert.That(stage.Tick(2).Kit.Sounds.On, Is.EqualTo("run.wav"));
        }

        [Test]
        public void WhoLeavesTakesAlongWhatWaits()
        {
            var stage = new EffectStage().Say("soundonce=start.wav,1,1;soundloop=run.wav,1,0").Play();
            stage.Stage.Level.Remove(stage.Clerk);
            stage.Kit.Sounds.RunOut("start.wav");
            Assert.That(stage.Tick(3).Kit.Sounds.On, Is.Empty);
        }

        [Test]
        public void AScriptThatEndsOrGoesRoundEndsNoSound()
        {
            var stage = new EffectStage().Say("soundloop=hum.wav,1,1;soundonce=bang.wav,2,1").Play();
            stage.Heard();
            stage.Tick(110);
            Assert.That(stage.Scene.IsPlaying, Is.False);
            Assert.That((stage.Heard(), stage.Kit.Sounds.On), Is.EqualTo(("", "hum.wav bang.wav")));
            var round = new EffectStage().Say("soundloop=hum.wav,1,1", 9f).Play(loops: true);
            round.Tick(95).Heard();
            Assert.That(round.Tick(20).Heard(), Does.Not.Contain("end"));
        }

        [Test]
        public void ANewLevelIsAsLoudAsEver()
        {
            var stage = new SceneStage();
            stage.Enter();
            Assert.That(stage.Kit.Notes.Take(), Is.EqualTo("dim 1 in 0"));
        }

        /// <summary>The third is not there, but its name is.</summary>
        [Test]
        public void ThePicturesOfTheDialogsBeamsAreReadAheadInANewLevel()
        {
            var stage = new SceneStage();
            stage.Enter();
            Assert.That(stage.Kit.Notes.Ahead, Is.EquivalentTo(new[] { "ray", "missing" }));
        }

        [Test]
        public void WhatAScriptWillAskForIsReadAheadAsItBegins()
        {
            var stage = new EffectStage()
                .Say("soundonce=a.wav,1,1;soundloop=b.wav,2,1;playdialogue=c.scn", 5f)
                .Say("np=101,0,null,0,d;npsimple=e", 9f)
                .Say("beam=0,2,0,1,0,0,1,1,0,0,1000,4,4,2,0,0,0;beam=0,2,0,1,0,0,1,1,0,0,1000,4,4,0,0,0,0", 8f)
                .SayOfTheScene("soundcenter=f.wav;soundcenterloop=g.wav,1", 7f).Play();
            Assert.That(stage.Kit.Notes.Ahead, Is.EquivalentTo(
                new HashSet<string> { "a.wav", "b.wav", "c.scn", "d", "e", "f.wav", "g.wav", "bolt" }));
            Assert.That(stage.Heard(), Is.Empty);
        }

        [Test]
        public void WhatTheNextScriptWillAskForIsReadAheadAsItTakesOver()
        {
            var stage = new EffectStage().Say("soundonce=a.wav,1,1", 1f).Write("second", 2f);
            stage.Play();
            stage.Stage.Dialogs.Say("chainscripts first second");
            stage.Kit.Notes.Ahead.Clear();
            stage.Tick(102);
            Assert.That(stage.Kit.Notes.Ahead, Is.EquivalentTo(new[] { "a.wav" }));
        }
    }
}
