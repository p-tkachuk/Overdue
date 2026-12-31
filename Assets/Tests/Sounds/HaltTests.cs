using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>What stands still with the game, and how the time goes otherwise.</summary>
    public sealed class HaltTests
    {
        private SoundStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new SoundStage();
            stage.Store.Lasts("song.mp3", 100f);
            stage.Store.Lasts("click", 100f);
        }

        [Test]
        public void TheGameStandsStillButNotTheMusicAndTheMenu()
        {
            stage.AddHum("hum", Vector3.Zero, "volume", "0.6");
            stage.Sounds.Play(SoundCue.Everywhere("song.mp3", 1f, true, SoundKind.Music));
            int word = stage.Sounds.Play(SoundCue.Everywhere("dialog/word.mp3"));
            stage.Pass(0.4f);
            float at = stage.Of("hum").At;
            stage.Frame(0.02f, Halt.Game);
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Pass(5f, halt: Halt.Game);
            Assert.That(stage.Of("hum").At, Is.EqualTo(at).Within(0.0001f));
            Assert.That(stage.Of("hum").Rate, Is.Zero);
            Assert.That(stage.Of("hum").Loudness, Is.EqualTo(0.6f).Within(SoundStage.NEARLY));
            Assert.That(stage.Of("dialog/word.mp3").Rate, Is.Zero);
            Assert.That(stage.Of("song.mp3").Rate, Is.EqualTo(1f));
            Assert.That(stage.Of("song.mp3").At, Is.EqualTo(5.4f).Within(0.05f));
            Assert.That(stage.Of("click").Rate, Is.EqualTo(1f));
            Assert.That(stage.Of("click").At, Is.EqualTo(5f).Within(0.05f));
            Assert.That(stage.Sounds.IsHeard(word));
            stage.Pass(0.1f);
            Assert.That(stage.Of("hum").Rate, Is.EqualTo(1f));
            Assert.That(stage.Of("hum").At, Is.EqualTo(at + 0.1f).Within(0.03f), "it goes on from where it was");
            stage.Pass(0.6f);
            Assert.That(stage.Sounds.IsHeard(word), Is.False);
        }

        [Test]
        public void WhatAMenuAsksForAsItOpensIsHeard()
        {
            stage.Pass(0.2f);
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Pass(0.5f, halt: Halt.Game);
            Assert.That(stage.Only.Rate, Is.EqualTo(1f));
            Assert.That(stage.Only.At, Is.EqualTo(0.5f).Within(0.05f));
        }

        [Test]
        public void EverythingStandsStill()
        {
            stage.AddHum("hum", Vector3.Zero);
            stage.Sounds.Play(SoundCue.Everywhere("song.mp3", 1f, true, SoundKind.Music));
            stage.Pass(0.4f);
            stage.Frame(0.02f, Halt.All);
            float at = stage.Of("song.mp3").At;
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Pass(2f, halt: Halt.All);
            foreach (HeardSound sound in stage.Heard.Sounds)
            {
                Assert.That(sound.Rate, Is.Zero, sound.Sound.Name);
            }

            Assert.That(stage.Of("song.mp3").At, Is.EqualTo(at).Within(0.0001f));
            stage.Pass(1f);
            Assert.That(stage.Of("song.mp3").At, Is.EqualTo(at + 1f).Within(0.03f));
        }

        [Test]
        public void NothingGoesOverWhileItStands()
        {
            int hum = stage.Sounds.Play(SoundCue.Everywhere("hum", 1f, true));
            int buzz = stage.Sounds.Play(SoundCue.Everywhere("buzz", 1f, true));
            stage.Sounds.Fade(hum, 1f, 0f, 1f);
            stage.Sounds.End(buzz, 1f);
            stage.Frame();
            stage.Pass(0.5f);
            stage.Pass(3f, halt: Halt.Game);
            Assert.That(stage.Of("hum").Loudness, Is.EqualTo(0.5f).Within(0.03f));
            Assert.That(stage.Of("buzz").Loudness, Is.EqualTo(0.5f).Within(0.03f));
            stage.Pass(0.25f);
            Assert.That(stage.Of("hum").Loudness, Is.EqualTo(0.25f).Within(0.05f));
        }

        [TestCase(Halt.Game)]
        [TestCase(Halt.All)]
        public void TheShareOfAllStandsStillToo(Halt halt)
        {
            stage.Sounds.Play(SoundCue.Everywhere("song.mp3", 1f, true, SoundKind.Music));
            stage.Sounds.Dim(0f, 1f);
            stage.Frame();
            stage.Pass(0.5f);
            stage.Pass(3f, halt: halt);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.5f).Within(0.03f));
            stage.Pass(0.25f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.25f).Within(0.05f));
        }

        [Test]
        public void ALevelBeginsNothingWhileItStands()
        {
            stage.Settings.Set("cl_footsteps", "1");
            stage.AddLeader();
            Entity bell = stage.Add("target_speaker", Vector3.Zero, "noise", "bell", "wait", "1");
            bell.Mover = new Motion { IsOn = true };
            stage.Frame();
            stage.AddHum("hum", Vector3.Zero);
            stage.Walk.Share = 0.1f;
            stage.Pass(3f, () => Assert.That(stage.Names, Is.Empty), Halt.Game);
            stage.Pass(3f, () => Assert.That(stage.Names, Is.Empty), Halt.All);
            stage.Pass(0.2f);
            Assert.That(stage.CountOf("hum"), Is.EqualTo(1));
            Assert.That(stage.CountOf("bell"), Is.EqualTo(1));
            Assert.That(stage.Heard.Sounds, Has.Count.EqualTo(3), "and a step");
        }

        [Test]
        public void SoundsDoNotGoFasterWithTheGame()
        {
            stage.AddHum("hum", Vector3.Zero);
            stage.Frame();
            stage.Clock.Rate = 0.25f;
            stage.Pass(0.5f);
            Assert.That(stage.Only.At, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(stage.Only.Rate, Is.EqualTo(1f));
        }

        [Test]
        public void AfterALongFrameAFadeIsStillHeard()
        {
            stage.Store.Lasts("long", 100f);
            int one = stage.Sounds.Play(SoundCue.Everywhere("long"));
            stage.Frame();
            stage.Frame(0.02f);
            stage.Sounds.Fade(one, 0f, 1f, 1f);
            stage.Frame(5f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.1f).Within(0.01f));
            Assert.That(stage.Only.At, Is.EqualTo(5.02f).Within(0.01f), "the sound itself has gone on");
            stage.Sounds.Bend(one, 1f, 2f, 1f);
            stage.Sounds.Dim(0f, 1f);
            stage.Frame(5f);
            Assert.That(stage.Only.Rate, Is.EqualTo(1.1f).Within(0.01f));
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.2f * 0.9f).Within(0.01f));
            stage.Sounds.End(one, 1f);
            stage.Frame(5f);
            Assert.That(stage.Names, Is.EqualTo("long"));
        }

        // The time of a long frame is told in the next one, and most of it lay before the sound.
        [Test]
        public void ASoundThatBeginsInALongFrameIsHeard()
        {
            stage.Store.Lasts("short", 0.5f);
            stage.Frame(0.02f);
            int one = stage.Sounds.Play(SoundCue.Everywhere("short"));
            stage.Frame(0.02f);
            stage.Frame(0.8f);
            Assert.That(stage.Sounds.IsHeard(one));
            Assert.That(stage.Only.At, Is.EqualTo(0.1f).Within(0.001f));
            stage.Frame(0.8f);
            Assert.That(stage.Sounds.IsHeard(one), Is.False, "the next one counts in full");
        }

        [Test]
        public void OneThatIsOverStandsAtItsEnd()
        {
            stage.Store.Lasts("short", 0.05f);
            stage.Sounds.Play(SoundCue.Everywhere("short"));
            stage.Frame();
            HeardSound heard = stage.Only;
            stage.Frame(0.08f);
            Assert.That(stage.Names, Is.Empty);
            Assert.That(heard.At, Is.EqualTo(0.05f));
        }
    }
}
