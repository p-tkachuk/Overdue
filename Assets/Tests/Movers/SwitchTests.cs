using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Lamps, sounds and sparks that are used by their names.</summary>
    public sealed class SwitchTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void AUseTurnsALampOffAndOn()
        {
            level.Add("light", "targetname", "lamp", "style", "33");

            level.Run.UseNamed("lamp");
            Assert.That(level.Level.Lights.Out, Is.EquivalentTo(new[] { 33 }));

            level.Run.UseNamed("lamp");
            Assert.That(level.Level.Lights.Out, Is.Empty);
        }

        [Test]
        public void ALampThatBeginsOutIsLit()
        {
            level.Add("light", "targetname", "lamp", "style", "33", "spawnflags", "1");
            level.Level.Lights.Out.Add(33);

            level.Run.UseNamed("lamp");

            Assert.That(level.Level.Lights.Out, Is.Empty);
        }

        // One is lit and the other out: after a use it is the other way round, and the second is asked last.
        [Test]
        public void OfSeveralLampsTheLastSaysHowTheStyleIs()
        {
            level.Add("light", "targetname", "lamp", "style", "33", "spawnflags", "1");
            level.Add("light", "targetname", "lamp", "style", "33");

            level.Run.UseNamed("lamp");
            Assert.That(level.Level.Lights.Out, Is.EquivalentTo(new[] { 33 }));

            level.Run.UseNamed("lamp");
            Assert.That(level.Level.Lights.Out, Is.Empty);
        }

        [Test]
        public void OnlyTheLampThatIsUsedTurnsOver()
        {
            Entity first = level.Add("light", "targetname", "lamp", "style", "33");
            Entity second = level.Add("light", "targetname", "lamp", "style", "33");

            level.Use(first);
            Assert.That(level.Level.Lights.Out, Is.EquivalentTo(new[] { 33 }));

            level.Use(second);
            Assert.That(level.Level.Lights.Out, Is.EquivalentTo(new[] { 33 }));

            level.Use(first);
            Assert.That(level.Level.Lights.Out, Is.Empty);
        }

        [Test]
        public void ASoundWithoutFlagsIsHeardOnceWithEachUse()
        {
            Entity speaker = level.Add("target_speaker", "targetname", "bell", "noise", "bell.wav");

            level.Run.UseNamed("bell");
            level.Run.UseNamed("bell");

            Assert.That(level.Machine.Heard, Is.EqualTo(new[] { (speaker, "bell.wav"), (speaker, "bell.wav") }));
            Assert.That(speaker.Hum, Is.Null);
        }

        [Test]
        public void ASoundThatGoesOnIsSwitched()
        {
            Entity speaker = level.Add("target_speaker", "targetname", "hum", "noise", "hum.wav", "spawnflags", "1");
            speaker.Hum = "hum.wav";

            level.Run.UseNamed("hum");
            Assert.That(speaker.Hum, Is.Null);
            Assert.That(speaker.Mover.IsOn, Is.False);

            level.Run.UseNamed("hum");
            Assert.That(speaker.Hum, Is.EqualTo("hum.wav"));
            Assert.That(speaker.Mover.IsOn, Is.True);
            Assert.That(level.Machine.Heard, Is.Empty);
        }

        [Test]
        public void ASoundThatBeginsSilentIsSwitchedOn()
        {
            Entity speaker = level.Add("target_speaker", "targetname", "hum", "noise", "hum.wav", "spawnflags", "2");

            level.Run.UseNamed("hum");

            Assert.That(speaker.Hum, Is.EqualTo("hum.wav"));
        }

        [Test]
        public void ASoundWithPausesIsOnlyMarked()
        {
            Entity speaker = level.Add(
                "target_speaker", "targetname", "drip", "noise", "drip.wav", "spawnflags", "1", "wait", "5");
            level.Pass(1);
            Assert.That(speaker.Mover.IsOn, Is.True);

            level.Run.UseNamed("drip");
            Assert.That(speaker.Mover.IsOn, Is.False);

            level.Run.UseNamed("drip");
            Assert.That(speaker.Mover.IsOn, Is.True);
            Assert.That(speaker.Hum, Is.Null);
        }

        [Test]
        public void SparksAreHiddenAndShownAgain()
        {
            Entity sparks = level.Add("spew", "targetname", "sparks");

            level.Run.UseNamed("sparks");
            Assert.That(sparks.Look.IsHidden, Is.True);

            level.Run.UseNamed("sparks");
            Assert.That(sparks.Look.IsHidden, Is.False);
        }

        [Test]
        public void WhatHasNothingToSwitchIsNoTrouble()
        {
            Entity lamp = level.Add("light", "targetname", "all", "style", "2");
            Entity silent = level.Add("target_speaker", "targetname", "all");
            Entity start = level.Add("info_player_start", "targetname", "all");

            level.Run.UseNamed("all");
            level.Pass(2);

            Assert.That(level.Machine.Heard, Is.Empty);
            Assert.That(level.Level.Lights.Out.Where(style => style >= 32), Is.Empty);
        }
    }
}
