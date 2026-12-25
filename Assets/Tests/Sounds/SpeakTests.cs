using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Voices, and the mouths that move to them.</summary>
    public sealed class SpeakTests
    {
        private const float MOMENT = 0.033f;

        // What a channel may be beside what it should be: a frame's worth of the rate at which mouths move, and some.
        private const float NEARLY = 0.3f;

        private VoiceStage stage;
        private Entity clerk;

        [SetUp]
        public void Begin()
        {
            stage = new VoiceStage();
            clerk = stage.Add("classname", "character_clerk");
        }

        [Test]
        public void AVoiceIsHeardEverywhere()
        {
            int number = stage.Voices.Speak(stage.WriteVoice("hello", "0,a"), new[] { clerk });
            Assert.That(number, Is.Not.EqualTo(0));
            stage.Frame();
            SoundCue cue = stage.Desk.Of("talk/hello.mp3").Cue;
            Assert.That(cue.Kind, Is.EqualTo(SoundKind.Voice));
            Assert.That(cue.Volume, Is.EqualTo(1f));
            Assert.That(cue.IsLooped, Is.False);
            Assert.That(cue.Source, Is.Null);
            Assert.That(cue.Place, Is.Null);
        }

        [TestCase("a", 0)]
        [TestCase("B", 1)]
        [TestCase("c", 2)]
        [TestCase("D", 3)]
        [TestCase("i", 8)]
        [TestCase("closed", 9)]
        [TestCase("Closed", 9)]
        public void TheMouthDoesWhatTheLineSays(string value, int channel)
        {
            stage.Voices.Speak(stage.WriteVoice("hello", "0," + value, "30,<None>"), new[] { clerk });
            stage.Pass(0.03f);
            Assert.That(clerk.Look.Face[channel], Is.EqualTo(0.3f).Within(NEARLY), "it opens with the rate 14");
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[channel], Is.EqualTo(1f));
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(1f), "nothing else is open");
        }

        [Test]
        public void OneFollowsTheOther()
        {
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "10,<none>", "20,c", "40,<none>"), new[] { clerk });
            stage.Pass(19f * MOMENT);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f), "through all that says nothing");
            Assert.That(clerk.Look.Face[2], Is.EqualTo(0f));
            stage.Pass(MOMENT + 0.04f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(0.45f).Within(NEARLY));
            Assert.That(clerk.Look.Face[2], Is.EqualTo(0.55f).Within(NEARLY));
            stage.Pass(0.1f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[2], Is.EqualTo(1f));
        }

        [Test]
        public void AfterTheLastLineTheMouthIsShut()
        {
            stage.Faces.Open(clerk, 12, 10f);
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "20,<none>"), new[] { clerk });
            stage.Pass(20f * MOMENT);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
            stage.Pass(2f * MOMENT + 0.02f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[12], Is.EqualTo(1f), "what it has not opened stays");
            Assert.That(stage.Desk.Has("talk/hello.mp3"), Is.True, "the voice goes on as long as its file");
        }

        [Test]
        public void MomentsMayBeLeftOut()
        {
            stage.Voices.Speak(stage.WriteVoice("hello", "12,b", "30,<none>"), new[] { clerk });
            stage.Pass(11f * MOMENT);
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(0f));
            stage.Pass(5f * MOMENT);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(1f));
        }

        [Test]
        public void TheLastLineCountsForAMomentToo()
        {
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "20,a"), new[] { clerk });
            int frames = 0;
            int open = 0;
            stage.Pass(1.5f, () =>
            {
                frames++;
                open = clerk.Look.Face[0] > 0f ? frames : open;
            });
            Assert.That(open * VoiceStage.SHORT, Is.EqualTo(21f * MOMENT).Within(1.6f * VoiceStage.SHORT));
        }

        [Test]
        public void TheMouthHasAColumn()
        {
            stage.Write("sound/two.scn", "soundfile=two.mp3 actor1=lips/two");
            stage.Write("sound/lips/two.lip", "Frame#,brows,mOUTH", "", "not a line", "0,a,b", "30,<none>,<none>");
            stage.Voices.Speak("two.scn", new[] { clerk });
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(1f));
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(1f));
        }

        [Test]
        public void EachHasLipsOfHisOwn()
        {
            Entity guard = stage.Add("classname", "character_guard");
            stage.Write("sound/two.scn", "SOUNDFILE=two.mp3", "Actor2=lips/guard", "actor1=lips/clerk", "other=1");
            stage.Write("sound/lips/clerk.lip", "Frame#,Mouth", "0,a", "30,<none>");
            stage.Write("sound/lips/guard.lip", "Frame#,Mouth", "0,b", "10,<none>");
            stage.Voices.Speak("two.scn", new[] { clerk, guard });
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
            Assert.That(guard.Look.Face[1], Is.EqualTo(1f));
            Assert.That(guard.Look.Face[0], Is.EqualTo(0f));
            stage.Pass(12f * MOMENT - 0.15f);
            Assert.That(guard.Look.Face[1], Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
        }

        [Test]
        public void WhoHasNoFaceIsPassedOver()
        {
            Entity guard = stage.Add("classname", "character_guard");
            stage.Write("sound/two.scn", "soundfile=two.mp3", "actor1=lips/clerk", "actor2=lips/guard");
            stage.Write("sound/lips/guard.lip", "Frame#,Mouth", "0,b", "10,<none>");
            Assert.That(stage.Voices.Speak("two.scn", new[] { null, guard, clerk }), Is.Not.EqualTo(0));
            stage.Pass(0.2f);
            Assert.That(guard.Look.Face[1], Is.EqualTo(1f));
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(0f));
            Assert.That(stage.Desk.Has("two.mp3"), Is.True);
        }

        [Test]
        public void WithoutLipsTheVoiceIsHeard()
        {
            stage.Write("sound/none.scn", "soundfile=none.mp3");
            stage.Write("sound/lost.scn", "soundfile=lost.mp3", "actor1=lips/lost");
            Assert.That(stage.Voices.Speak("none.scn", new[] { clerk }), Is.Not.EqualTo(0));
            Assert.That(stage.Voices.Speak("lost.scn", new[] { clerk }), Is.Not.EqualTo(0));
            stage.Pass(0.2f);
            Assert.That(stage.Desk.Has("none.mp3"), Is.True);
            Assert.That(stage.Desk.Has("lost.mp3"), Is.True);
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(0f));
        }

        [Test]
        public void WithoutTheVoiceTheMouthMoves()
        {
            stage.Desk.Missing.UnionWith(new[] { "talk/hello.mp3", "talk/hello.wav" });
            int number = stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "30,<none>"), new[] { clerk });
            Assert.That(number, Is.Not.EqualTo(0));
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
            stage.Voices.End(number);
            stage.Pass(0.03f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(0f));
        }

        [Test]
        public void WhenItsSoundIsEndedTheMouthGoesOn()
        {
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "15,b", "30,<none>"), new[] { clerk });
            stage.Pass(0.2f);
            stage.Say("stopsound", "talk/hello.mp3");
            stage.Pass(0.5f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(1f));
        }

        [Test]
        public void AVoiceMayBeAWave()
        {
            stage.Desk.Missing.Add("talk/hello.mp3");
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a"), new[] { clerk });
            stage.Frame();
            Assert.That(stage.Desk.Of("talk/hello.wav").Cue.Kind, Is.EqualTo(SoundKind.Voice));
        }

        [Test]
        public void WhatNamesNoVoiceIsNothing()
        {
            stage.Write("sound/mute.scn", "actor1=lips/hello");
            stage.WriteVoice("hello", "0,a");
            Assert.That(stage.Voices.Speak("mute.scn", new[] { clerk }), Is.EqualTo(0));
            Assert.That(stage.Voices.Speak("gone.scn", new[] { clerk }), Is.EqualTo(0));
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(0f));
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void WhoOnlyReadsHearsNothing()
        {
            stage.Settings.Set("subtitles", "1");
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "30,<none>"), new[] { clerk });
            stage.Pass(0.2f);
            Assert.That(stage.Desk.Of("talk/hello.mp3").Volume.Now, Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
        }

        [TestCase("0")]
        [TestCase("2")]
        public void WhoReadsAndListensHearsIt(string subtitles)
        {
            stage.Settings.Set("subtitles", subtitles);
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "30,<none>"), new[] { clerk });
            stage.Pass(0.2f);
            Assert.That(stage.Desk.Of("talk/hello.mp3").Volume.Now, Is.EqualTo(1f));
        }

        [Test]
        public void ThePartAddsTheVariable()
        {
            var fresh = new SoundSettings();
            VoiceUnderTest.CreateVoices(stage.Disk, stage.Desk, stage.Faces, fresh, stage.Clock);
            Assert.That(fresh.Text("subtitles"), Is.EqualTo("0"));
        }

        [Test]
        public void ItEndsWithItsMouths()
        {
            Entity guard = stage.Add("classname", "character_guard");
            int first = stage.Voices.Speak(stage.WriteVoice("first", "0,a", "90,<none>"), new[] { clerk });
            int second = stage.Voices.Speak(stage.WriteVoice("second", "0,b", "90,<none>"), new[] { guard });
            Assert.That(first, Is.Not.EqualTo(second));
            stage.Pass(0.2f);
            stage.Voices.End(first);
            stage.Pass(0.03f);
            Assert.That(stage.Desk.Has("talk/first.mp3"), Is.False);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(0f));
            stage.Pass(0.5f);
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(0f), "nothing comes later");
            Assert.That(stage.Desk.Has("talk/second.mp3"), Is.True);
            Assert.That(guard.Look.Face[1], Is.EqualTo(1f));
            stage.Voices.End(first);
            stage.Voices.End(0);
            stage.Voices.Leave();
            stage.Pass(0.03f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
            Assert.That(guard.Look.Face[1], Is.EqualTo(0f));
        }

        [Test]
        public void TheMouthStandsStillWithTheVoice()
        {
            stage.Voices.Speak(stage.WriteVoice("hello", "0,a", "20,b", "40,<none>"), new[] { clerk });
            stage.Pass(10f * MOMENT);
            stage.Pass(5f, null, Halt.Game);
            stage.Pass(5f, null, Halt.All);
            stage.Pass(8f * MOMENT);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
            Assert.That(clerk.Look.Face[1], Is.EqualTo(0f));
            stage.Pass(2f * MOMENT + 0.12f);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(1f));
            Assert.That(stage.Desk.Of("talk/hello.mp3").At, Is.EqualTo(20f * MOMENT + 0.12f).Within(0.03f));
        }

        [Test]
        public void WhatWasReadAheadIsNotReadAgain()
        {
            string name = stage.WriteVoice("hello", "0,a", "30,<none>");
            stage.Voices.Ahead(name);
            Assert.That(stage.Desk.Awaited, Is.EqualTo(new[] { "talk/hello.mp3" }));
            stage.Voices.Ahead("gone.scn");
            stage.Disk.Files.Clear();
            stage.Voices.Speak(name, new[] { clerk });
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[0], Is.EqualTo(1f));
            Assert.That(stage.Desk.Has("talk/hello.mp3"), Is.True);
        }

        [Test]
        public void BrokenFilesThrowNothing()
        {
            stage.Disk.Files["sound/noise.scn"] = new byte[] { 0, 255, 61, 10, 13, 61, 0 };
            stage.Write("sound/odd.scn", "soundfile=odd.mp3", "actor=lips/x", "actor0=lips/x", "actor11=lips/x", "actor1");
            stage.Write("sound/empty.scn", "soundfile=empty.mp3", "actor1=lips/empty", "actor2=lips/noise");
            stage.Write("sound/lips/empty.lip");
            stage.Write("sound/lips/noise.lip", "Mouth", "x,,,", ",a", "5", "7,", "8,q", "one,b");
            foreach (string name in new[] { "noise.scn", "odd.scn", "empty.scn" })
            {
                Assert.DoesNotThrow(() => stage.Voices.Speak(name, new[] { clerk, clerk }));
            }

            Assert.DoesNotThrow(() => stage.Pass(1f));
        }
    }
}
