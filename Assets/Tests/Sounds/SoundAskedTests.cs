using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What somebody asks for, and how it begins and ends.</summary>
    public sealed class SoundAskedTests
    {
        private SoundStage stage;
        private Entity cook;

        [SetUp]
        public void SetUp()
        {
            stage = new SoundStage();
            cook = stage.Add("monster_cook", Vector3.Zero);
        }

        [Test]
        public void ASoundIsHeardOnceAndIsOver()
        {
            stage.Store.Lasts("clang", 0.5f);
            int number = stage.Sounds.Play(new SoundCue("clang", cook, 0.6f));
            Assert.That(number, Is.Not.Zero);
            Assert.That(stage.Sounds.IsHeard(number));
            stage.Frame(0.1f);
            Assert.That(stage.Only.At, Is.Zero, "it begins");
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.6f).Within(SoundStage.NEARLY));
            stage.Frame(0.1f);
            Assert.That(stage.Only.At, Is.EqualTo(0.1f).Within(0.001f));
            stage.Frame(0.35f);
            Assert.That(stage.Only.At, Is.EqualTo(0.45f).Within(0.001f));
            Assert.That(stage.Sounds.IsHeard(number));
            stage.Frame(0.1f);
            Assert.That(stage.Names, Is.Empty);
            Assert.That(stage.Sounds.IsHeard(number), Is.False);
        }

        [Test]
        public void ManyCanBeHeardAtOnce()
        {
            int first = stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            int second = stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            int third = stage.Sounds.Play(new SoundCue("clang", new Vector3(5f, 0f, 0f), 1f));
            int fourth = stage.Sounds.Play(SoundCue.Everywhere("clang"));
            stage.Frame();
            Assert.That(stage.CountOf("clang"), Is.EqualTo(4));
            Assert.That(new[] { first, second, third, fourth }, Is.Unique);
            stage.Sounds.End(second);
            stage.Frame();
            Assert.That(stage.CountOf("clang"), Is.EqualTo(3));
            Assert.That(stage.Sounds.IsHeard(first) && stage.Sounds.IsHeard(third) && stage.Sounds.IsHeard(fourth));
        }

        [Test]
        public void ItComesFromWhereItWasAskedFor()
        {
            cook.Lowest = new Vector3(-16f, -16f, 0f);
            cook.Highest = new Vector3(16f, 16f, 60f);
            cook.PutAt(new Vector3(50f, 0f, 0f), Vector3.Zero);
            stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            stage.Sounds.Play(new SoundCue("drip", new Vector3(7f, 8f, 9f), 1f));
            stage.Sounds.Play(new SoundCue("wind", new Vector3(7f, 8f, 9f), 1f, 0f));
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Frame();
            SoundStage.AssertNear(stage.Of("clang").Place, new Vector3(50f, 0f, 30f));
            SoundStage.AssertNear(stage.Of("drip").Place, new Vector3(7f, 8f, 9f));
            Assert.That(stage.Of("wind").Place, Is.Null);
            Assert.That(stage.Of("click").Place, Is.Null);
            cook.PutAt(new Vector3(90f, 0f, 0f), Vector3.Zero);
            stage.Frame(0.02f);
            SoundStage.AssertNear(stage.Of("clang").Place, new Vector3(90f, 0f, 30f));
        }

        [Test]
        public void ASoundCanBeTakenElsewhere()
        {
            int drip = stage.Sounds.Play(new SoundCue("drip", new Vector3(7f, 8f, 9f), 1f));
            int clang = stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            stage.Frame();
            stage.Sounds.Move(drip, new Vector3(70f, 80f, 90f));
            stage.Sounds.Move(clang, new Vector3(70f, 80f, 90f));
            stage.Frame(0.02f);
            SoundStage.AssertNear(stage.Of("drip").Place, new Vector3(70f, 80f, 90f));
            SoundStage.AssertNear(stage.Of("clang").Place, Vector3.Zero);
        }

        [Test]
        public void AChannelHasOneSound()
        {
            int first = stage.Sounds.Play(new SoundCue("clang", cook, 1f, channel: 2));
            stage.Frame();
            int other = stage.Sounds.Play(new SoundCue("clang", cook, 1f, channel: 3));
            stage.Frame();
            Assert.That(stage.Sounds.Find(cook, 2), Is.EqualTo(first));
            int second = stage.Sounds.Play(new SoundCue("clang", cook, 1f, channel: 2));
            stage.Frame();
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(stage.Sounds.IsHeard(first), Is.False);
            Assert.That(stage.Sounds.Find(cook, 2), Is.EqualTo(second));
            Assert.That(stage.Sounds.Find(cook, 3), Is.EqualTo(other));
            Assert.That(stage.Sounds.Find(cook, 1), Is.Zero);
            Assert.That(stage.Sounds.Find(stage.Level.Entities[0], 2), Is.Zero);
            Assert.That(stage.CountOf("clang"), Is.EqualTo(2));
            stage.Sounds.Play(new SoundCue("nothing", cook, 1f, channel: 2));
            Assert.That(stage.Sounds.Find(cook, 2), Is.Zero, "a missing sound ends the one before too");
        }

        // The game keeps one sound of each to tell of, and tells of it once in a tick.
        [Test]
        public void OfThoseOnChannelsOnlyTheLastBeforeAFrameIsHeard()
        {
            stage.Sounds.Play(new SoundCue("squash", cook, 1f, channel: 1));
            stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            int last = stage.Sounds.Play(new SoundCue("scream", cook, 1f, channel: 4));
            stage.Frame();
            Assert.That(stage.Names, Is.EqualTo("clang scream"), "one that was asked for without a channel stays");
            Assert.That(stage.Sounds.Find(cook, 1), Is.Zero);
            Assert.That(stage.Sounds.Find(cook, 4), Is.EqualTo(last));

            stage.Sounds.Play(new SoundCue("squash", cook, 1f, channel: 1));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("clang scream squash"), "one that a frame has had is not lost");
        }

        [Test]
        public void ALoopThatIsLetEndGoesThroughToItsEnd()
        {
            stage.Store.Lasts("hum", 1f);
            int hum = stage.Sounds.Play(new SoundCue("hum", cook, 1f, 1f, 2, true));
            stage.Pass(1.5f);
            stage.Sounds.LetEnd(hum);
            stage.Pass(0.4f, () => Assert.That(stage.Names, Is.EqualTo("hum")));
            stage.Pass(0.2f);
            Assert.That(stage.Names, Is.Empty);
            Assert.That(stage.Sounds.IsHeard(hum), Is.False);
        }

        [Test]
        public void AskedForAgainALoopGoesOn()
        {
            int first = stage.Sounds.Play(new SoundCue("hum", cook, 0.3f, 1f, 2, true));
            stage.Pass(0.5f);
            HeardSound hum = stage.Only;
            Assert.That(stage.Sounds.Play(new SoundCue("HUM", cook, 0.7f, 0f, 2, true)), Is.EqualTo(first));
            stage.Frame(0.02f);
            Assert.That(stage.Only, Is.SameAs(hum));
            Assert.That(hum.At, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(hum.Loudness, Is.EqualTo(0.7f).Within(SoundStage.NEARLY));
            Assert.That(hum.Place, Is.Null, "the new attenuation");

            stage.Sounds.Fade(first, 0.2f, 0.2f, 0f);
            stage.Sounds.Play(new SoundCue("hum", cook, 0.7f, 0f, 2, true));
            stage.Frame(0.02f);
            Assert.That(hum.Loudness, Is.EqualTo(0.2f).Within(SoundStage.NEARLY), "what it went over to");

            Assert.That(stage.Sounds.Play(new SoundCue("buzz", cook, 1f, 1f, 2, true)), Is.Not.EqualTo(first));
            int once = stage.Sounds.Play(new SoundCue("buzz", cook, 1f, 1f, 2));
            Assert.That(stage.Sounds.Play(new SoundCue("buzz", cook, 1f, 1f, 2, true)), Is.Not.EqualTo(once));
            stage.Frame(0.02f);
            Assert.That(stage.Only.Sound.Name, Is.EqualTo("buzz"));
            Assert.That(stage.Only.IsLooped);
        }

        [Test]
        public void ADoorHasOneSoundAtATime()
        {
            Entity door = stage.Add("func_door", Vector3.Zero, "volume", "0.4", "attenuation", "-1");
            stage.Sounds.Play(new SoundCue("set_out", door));
            stage.Sounds.Play(new SoundCue("clang", door, 1f));
            stage.Frame();
            stage.Sounds.Play(new SoundCue("clang", door, 1f, channel: 1));
            stage.Frame(0.02f);
            Assert.That(stage.Of("set_out").Loudness, Is.EqualTo(0.4f).Within(SoundStage.NEARLY));
            Assert.That(stage.Of("set_out").Place, Is.Null);
            Assert.That(stage.CountOf("clang"), Is.EqualTo(2));
            stage.Sounds.Play(new SoundCue("arrive", door));
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("set_out"), Is.Zero);
            Assert.That(stage.CountOf("arrive"), Is.EqualTo(1));
            Assert.That(stage.CountOf("clang"), Is.EqualTo(2), "what others asked for at it goes on");
        }

        [TestCase("no_such")]
        [TestCase("")]
        public void ASoundThatIsNotThereEndsTheOneBefore(string name)
        {
            Entity door = stage.Add("func_door", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("set_out", door));
            stage.Frame();
            Assert.That(stage.Sounds.Play(new SoundCue(name, door)), Is.Zero);
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void ASpeakerCutsItselfShort()
        {
            Entity speaker = stage.Add("target_speaker", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("clang", speaker));
            stage.Pass(0.2f);
            HeardSound first = stage.Only;
            stage.Sounds.Play(new SoundCue("clang", speaker));
            stage.Frame();
            Assert.That(stage.Only, Is.Not.SameAs(first));
            Assert.That(stage.Only.At, Is.Zero);
        }

        [Test]
        public void SoundsEndByNameByNumberAndBySource()
        {
            Entity pipe = stage.AddHum("clang", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            stage.Sounds.Play(new SoundCue("drip", cook, 1f));
            stage.Sounds.Play(new SoundCue("drip", pipe, 1f));
            int click = stage.Sounds.Play(SoundCue.Everywhere("click"));
            int second = stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Sounds.Play(SoundCue.Everywhere("clang"));
            stage.Frame();
            Assert.That(stage.Names, Is.EqualTo("clang clang clang click click drip drip"));
            Assert.That(stage.Sounds.Find("CLICK"), Is.EqualTo(click));
            Assert.That(stage.Sounds.Find("drip"), Is.Zero, "it has a source");
            stage.Sounds.End(click);
            Assert.That(stage.Sounds.Find("click"), Is.EqualTo(second));
            stage.Sounds.End(pipe);
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("clang clang clang click drip"));
            stage.Sounds.End("Clang");
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("clang click drip"), "the hum stays");
            stage.Sounds.End(cook);
            stage.Sounds.End(12345);
            stage.Sounds.End("other");
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("clang click"));
        }

        [Test]
        public void AllEndButTheMusicAndTheHums()
        {
            stage.AddHum("hum", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Sounds.Play(SoundCue.Everywhere("dialog/word.mp3"));
            stage.Sounds.Play(SoundCue.Everywhere("song.mp3", kind: SoundKind.Music));
            stage.Frame();
            stage.Sounds.EndAll();
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("hum song.mp3"));
        }

        [Test]
        public void WhatIsEndedBeforeAFrameIsNotHeard()
        {
            stage.Sounds.End(stage.Sounds.Play(new SoundCue("clang", cook, 1f)));
            stage.Frame();
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void AVolumeGoesOverEvenly()
        {
            int hum = stage.Sounds.Play(new SoundCue("hum", cook, 0.3f, 1f, 1, true));
            stage.Sounds.Fade(hum, 0.8f, 0.2f, 2f);
            AssertAfter(0f, 0.8f);
            AssertAfter(0.5f, 0.65f);
            AssertAfter(1f, 0.35f);
            AssertAfter(1f, 0.2f);
            stage.Sounds.Fade(hum, 0f, 1f, 1f);
            AssertAfter(0.5f, 0.5f);
            stage.Sounds.Fade(hum, 0f, 3f, 0f);
            AssertAfter(0.02f, 1f);
            stage.Sounds.Fade(hum, 0.1f, 0.6f, 0f);
            AssertAfter(0.02f, 0.6f);
        }

        [Test]
        public void ASoundEndsSoftly()
        {
            int hum = stage.Sounds.Play(new SoundCue("hum", cook, 0.8f, 1f, 1, true));
            int buzz = stage.Sounds.Play(SoundCue.Everywhere("buzz", 0.6f, true));
            stage.Sounds.Fade(hum, 0.4f, 0.4f, 0f);
            stage.Frame();
            stage.Sounds.End(hum, 1f);
            stage.Sounds.End("buzz", 2f);
            stage.Pass(0.5f);
            Assert.That(stage.Of("hum").Loudness, Is.EqualTo(0.2f).Within(0.01f));
            Assert.That(stage.Of("buzz").Loudness, Is.EqualTo(0.45f).Within(0.01f));
            stage.Pass(0.6f);
            Assert.That(stage.Sounds.IsHeard(hum), Is.False);
            Assert.That(stage.Sounds.IsHeard(buzz));
            stage.Pass(1f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void ASoundRunsFasterAndSlower()
        {
            stage.Store.Lasts("hum", 100f);
            int hum = stage.Sounds.Play(new SoundCue("hum", cook, 1f, 1f, 1, true));
            stage.Sounds.Bend(hum, 1f, 3f, 2f);
            stage.Frame();
            Assert.That(stage.Only.Rate, Is.EqualTo(1f).Within(0.001f));
            stage.Pass(1f);
            Assert.That(stage.Only.Rate, Is.EqualTo(2f).Within(0.001f));
            Assert.That(stage.Only.At, Is.EqualTo(1.5f).Within(0.05f));
            stage.Pass(2f);
            Assert.That(stage.Only.Rate, Is.EqualTo(3f).Within(0.001f));
            Assert.That(stage.Only.At, Is.EqualTo(7f).Within(0.05f));
            stage.Sounds.Bend(hum, -1f, -1f, 0f);
            stage.Pass(1f);
            Assert.That(stage.Only.Rate, Is.Zero);
            Assert.That(stage.Only.At, Is.EqualTo(7f).Within(0.05f));
        }

        [Test]
        public void ABentSoundGoesOnByTheRateThatItHad()
        {
            stage.Store.Lasts("hum", 10f);
            int hum = stage.Sounds.Play(new SoundCue("hum", cook, 1f, 1f, 1, true));
            stage.Frame();
            stage.Sounds.Bend(hum, 1f, 3f, 1f);
            foreach ((float at, float rate) in new[] { (0.1f, 1.2f), (0.22f, 1.4f) })
            {
                stage.Frame(0.1f);
                Assert.That(stage.Only.At, Is.EqualTo(at).Within(0.002f));
                Assert.That(stage.Only.Rate, Is.EqualTo(rate).Within(0.002f));
            }
        }

        [Test]
        public void AFasterSoundIsOverSooner()
        {
            int clang = stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            stage.Sounds.Bend(clang, 4f, 4f, 0f);
            stage.Frame();
            stage.Pass(0.2f);
            Assert.That(stage.Sounds.IsHeard(clang));
            stage.Pass(0.1f);
            Assert.That(stage.Sounds.IsHeard(clang), Is.False);
        }

        [Test]
        public void EverythingCanBeMadeSofter()
        {
            stage.AddHum("hum", Vector3.Zero, "volume", "0.8");
            stage.Sounds.Dim(0.5f, 1f);
            AssertAfter(0f, 0.8f);
            AssertAfter(0.5f, 0.6f);
            AssertAfter(1f, 0.4f);
            stage.Sounds.Dim(1f, 1f);
            AssertAfter(0.5f, 0.6f);
            AssertAfter(1f, 0.8f);
        }

        [Test]
        public void WhoIsGoneIsHeardToTheEndOfASound()
        {
            cook.PutAt(new Vector3(30f, 0f, 0f), Vector3.Zero);
            stage.Sounds.Play(new SoundCue("clang", cook, 1f));
            stage.Sounds.Play(new SoundCue("hum", cook, 1f, 1f, 1, true));
            stage.Pass(0.1f);
            stage.Level.Remove(cook);
            stage.Pass(0.5f);
            Assert.That(stage.Names, Is.EqualTo("clang"));
            SoundStage.AssertNear(stage.Only.Place, new Vector3(30f, 0f, 0f));
        }

        [TestCase("nothing")]
        [TestCase("")]
        [TestCase(null)]
        public void WithoutASoundNothingIsHeard(string name)
        {
            Assert.That(stage.Sounds.Play(new SoundCue(name, cook)), Is.Zero);
            Assert.That(stage.Sounds.Play(new SoundCue(name, cook, 1f)), Is.Zero);
            Assert.That(stage.Sounds.Play(SoundCue.Everywhere(name)), Is.Zero);
            stage.Sounds.End(name);
            Assert.That(stage.Sounds.Find(name), Is.Zero);
            Assert.That(stage.Sounds.IsHeard(0), Is.False);
            stage.Frame();
            Assert.That(stage.Names, Is.Empty);
        }

        private void AssertAfter(float seconds, float loudness)
        {
            if (seconds == 0f)
            {
                stage.Frame();
            }

            stage.Pass(seconds);
            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(0.01f), $"after {seconds} seconds more");
        }
    }
}
