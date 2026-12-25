using NUnit.Framework;
using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What dialogs and the console ask for by words.</summary>
    public sealed class SoundCommandTests
    {
        private const string WAVE = "Games/horn.wav";

        private VoiceStage stage;
        private Entity clerk;

        [SetUp]
        public void Begin()
        {
            stage = new VoiceStage();
            clerk = stage.Add("classname", "character_clerk", "targetname", "Teller");
        }

        [TestCase("playsound", false)]
        [TestCase("PlaySound", false)]
        [TestCase("loopsound", true)]
        public void AFileAloneIsHeardEverywhere(string command, bool isLooped)
        {
            stage.Say(command, WAVE);
            SoundCue cue = stage.Desk.Of(WAVE).Cue;
            Assert.That(cue.Volume, Is.EqualTo(1f));
            Assert.That(cue.IsLooped, Is.EqualTo(isLooped));
            Assert.That(cue.Source, Is.Null);
            Assert.That(cue.Place, Is.Null);
            Assert.That(cue.Kind, Is.Null, "it goes by the name");
        }

        [TestCase("playsound", false)]
        [TestCase("loopsound", true)]
        public void ItIsHeardAtSomebody(string command, bool isLooped)
        {
            stage.Say(command, WAVE, "teller", ".9", "1.0");
            SoundCue cue = stage.Desk.Of(WAVE).Cue;
            Assert.That(cue.Source, Is.SameAs(clerk));
            Assert.That(cue.Volume, Is.EqualTo(0.9f));
            Assert.That(cue.Attenuation, Is.EqualTo(1f));
            Assert.That(cue.IsLooped, Is.EqualTo(isLooped));
            Assert.That(cue.Channel, Is.EqualTo(0));
        }

        [Test]
        public void VolumeAndAttenuationMayBeLeftOut()
        {
            stage.Say("playsound", "a", "teller");
            Assert.That(stage.Desk.Of("a").Cue.Volume, Is.EqualTo(0.5f));
            Assert.That(stage.Desk.Of("a").Cue.Attenuation, Is.EqualTo(2f));
            stage.Say("playsound", "b", "teller", "0.25");
            Assert.That(stage.Desk.Of("b").Cue.Volume, Is.EqualTo(0.25f));
            Assert.That(stage.Desk.Of("b").Cue.Attenuation, Is.EqualTo(2f));
        }

        [Test]
        public void SomebodyIsFoundByNumberAndByName()
        {
            Entity guard = stage.Add("classname", "character_guard", "sequence", "guard1");
            Entity teller = stage.Add("classname", "character_guard", "targetname", "TELLER");
            Entity both = stage.Add("classname", "character_guard", "targetname", "guard1");
            stage.Say("playsound", "number", guard.Number.ToString());
            Assert.That(stage.Desk.Of("number").Cue.Source, Is.SameAs(guard));
            stage.Say("playsound", "first", "teller");
            Assert.That(stage.Desk.Of("first").Cue.Source, Is.SameAs(clerk));
            stage.Say("playsound", "target", "guard1");
            Assert.That(stage.Desk.Of("target").Cue.Source, Is.SameAs(both), "a targetname before a sequence");
            stage.Level.Remove(both);
            stage.Say("playsound", "sequence", "GUARD1");
            Assert.That(stage.Desk.Of("sequence").Cue.Source, Is.SameAs(guard));
            stage.Level.Remove(clerk);
            stage.Say("playsound", "next", "teller");
            Assert.That(stage.Desk.Of("next").Cue.Source, Is.SameAs(teller));
        }

        [Test]
        public void AtNobodyNothingIsHeard()
        {
            stage.Say("playsound", WAVE, "nobody", "1", "1");
            stage.Say("playsound", WAVE, "999", "1", "1");
            stage.Level = null;
            stage.Say("playsound", WAVE, "teller", "1", "1");
            Assert.That(stage.Desk.Sounds, Is.Empty);
            stage.Say("playsound", WAVE);
            Assert.That(stage.Desk.Has(WAVE), Is.True, "everywhere needs no level");
        }

        [Test]
        public void AStarIsNobodysPlace()
        {
            stage.Say("playsound", "a", "*", "0.7");
            Assert.That(stage.Desk.Of("a").Cue.Source, Is.Null);
            Assert.That(stage.Desk.Of("a").Cue.Volume, Is.EqualTo(0.7f));
            stage.Say("loopsound", "b", "*");
            Assert.That(stage.Desk.Of("b").Cue.Volume, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheNumberIsAnswered()
        {
            CommandLine line = stage.Say("loopsound", WAVE, "teller", "0.4", "1.0", "@i");
            Assert.That(line.Answers[4], Is.EqualTo(stage.Desk.Of(WAVE).Number));
            stage.Desk.Missing.Add("gone");
            Assert.That(stage.Say("loopsound", "gone", "teller", "0.4", "1.0", "@i").Answers[4], Is.EqualTo(0.0));
            Assert.That(stage.Say("loopsound", WAVE, "nobody", "0.4", "1.0", "@i").Answers[4], Is.EqualTo(0.0));
            Assert.That(stage.Say("loopsound", WAVE, "teller", "0.4", "1.0").Answers, Is.Empty);
        }

        [Test]
        public void ItIsStoppedByItsName()
        {
            stage.Say("loopsound", WAVE);
            stage.Say("loopsound", WAVE, "teller");
            stage.Say("loopsound", "other");
            stage.Say("stopsound", "games/HORN.wav");
            stage.Frame();
            Assert.That(stage.Desk.Has(WAVE), Is.False);
            stage.Say("stopsound", "other", "20");
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("other").Volume.Now, Is.EqualTo(0.5f).Within(0.03f));
            stage.Pass(1.1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void ItIsStoppedAtSomebody()
        {
            Entity guard = stage.Add("classname", "character_guard");
            string number = guard.Number.ToString();
            stage.Say("loopsound", WAVE, "teller");
            stage.Say("loopsound", WAVE, number);
            stage.Say("loopsound", WAVE, number);
            stage.Say("loopsound", "other", number);
            stage.Frame();
            stage.Say("StopSound_ByEdict", WAVE.ToUpperInvariant(), number);
            stage.Frame();
            Assert.That(stage.Desk.Sounds.Count, Is.EqualTo(2));
            Assert.That(stage.Desk.Of(WAVE).Cue.Source, Is.SameAs(clerk));
            stage.Say("stopsound_byedict", number);
            stage.Say("stopsound_byedict", WAVE, "999");
            Assert.That(stage.Desk.Sounds.Count, Is.EqualTo(2));
        }

        [Test]
        public void ItIsStoppedByItsNumber()
        {
            stage.Say("loopsound", "a", "teller");
            stage.Say("loopsound", "b", "teller");
            stage.Say("stopsoundid", stage.Desk.Of("a").Number.ToString());
            stage.Say("stopsoundid", "0");
            stage.Frame();
            Assert.That(stage.Desk.Has("a"), Is.False);
            Assert.That(stage.Desk.Has("b"), Is.True);
        }

        [Test]
        public void AllAreStopped()
        {
            stage.Say("APE_stopallsounds");
            Assert.That(stage.Desk.EndedAll, Is.EqualTo(1));
        }

        [Test]
        public void ASoundIsWantedSoon()
        {
            stage.Say("cachesound", WAVE);
            Assert.That(stage.Desk.Awaited, Is.EqualTo(new[] { WAVE }));
        }

        [TestCase(4726f, 0.5f)]
        [TestCase(-4726f, 1.5f)]
        [TestCase(20000f, 0.01f)]
        public void WhoComesNearerIsHeardHigher(float speed, float rate)
        {
            VoiceStage.Put(clerk, 100000f);
            string number = stage.Say("loopsound", WAVE, "teller", "1", "1", "@i").Answers[4].ToString();
            stage.Say("setdoppler", number);
            stage.Frame();
            stage.Pass(0.2f, () => Assert.That(stage.Desk.Of(WAVE).Rate.Now, Is.EqualTo(1f).Within(0.001f), "he stands"));
            float x = 100000f;
            for (int frame = 0; frame < 20; frame++)
            {
                x += speed * VoiceStage.SHORT;
                VoiceStage.Put(clerk, x);
                stage.Frame();
                if (frame > 1)
                {
                    Assert.That(stage.Desk.Of(WAVE).Rate.Now, Is.EqualTo(rate).Within(0.02f));
                }
            }
        }

        [Test]
        public void BetweenTwoTicksHeIsHeardOnHisWay()
        {
            VoiceStage.Put(clerk, 100000f);
            string number = stage.Say("loopsound", WAVE, "teller", "1", "1", "@i").Answers[4].ToString();
            stage.Say("setdoppler", number);
            do
            {
                stage.Frame();
            }
            while (!stage.Clock.IsTick);

            clerk.MoveTo(new Vector3(100094.52f, 0f, 0f), Vector3.Zero);
            stage.Frame();
            for (int frame = 0; frame < 3; frame++)
            {
                stage.Frame();
                Assert.That(stage.Desk.Of(WAVE).Rate.Now, Is.EqualTo(0.9f).Within(0.02f));
            }
        }

        [Test]
        public void OnlyTheOneThatIsAskedForIsHeardComing()
        {
            VoiceStage.Put(clerk, 100000f);
            string number = stage.Say("loopsound", WAVE, "teller", "1", "1", "@i").Answers[4].ToString();
            stage.Say("loopsound", "other.wav", "teller");
            stage.Say("setdoppler", number);
            for (int frame = 0; frame < 10; frame++)
            {
                VoiceStage.Put(clerk, 100000f - (frame * 945.2f * VoiceStage.SHORT));
                stage.Frame();
            }

            Assert.That(stage.Desk.Of(WAVE).Rate.Now, Is.EqualTo(1.1f).Within(0.02f));
            Assert.That(stage.Desk.Of("other.wav").Rate.Now, Is.EqualTo(1f));
        }

        [Test]
        public void ItIsTheWayBetweenTheTwoThatCounts()
        {
            VoiceStage.Put(clerk, 5000f);
            string number = stage.Say("loopsound", WAVE, "teller", "1", "1", "@i").Answers[4].ToString();
            stage.Say("setdoppler", number);
            stage.Say("setdoppler", "0");
            for (int frame = 0; frame < 20; frame++)
            {
                stage.Heard.Ear = new Eye(new Vector3(frame * 945.2f * VoiceStage.SHORT, 0f, 0f), Vector3.Zero, 90f);
                stage.Frame();
                if (frame > 2)
                {
                    Assert.That(stage.Desk.Of(WAVE).Rate.Now, Is.EqualTo(1.1f).Within(0.01f));
                }
            }
        }

        [Test]
        public void MusicIsAskedForToo()
        {
            stage.Music.Enter(stage.Level);
            stage.Say("playlevelmusic", "town");
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
            Assert.That(stage.Desk.Of("town").Cue.Kind, Is.EqualTo(SoundKind.Music));
            stage.Say("pauselevelmusic");
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0f));
            stage.Say("resumelevelmusic");
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
            stage.Say("playlevelmusic", "harbour", "0.5");
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("harbour").Volume.Now, Is.EqualTo(0.5f).Within(0.001f));
            stage.Say("playlevelmusic", "");
            stage.Pass(3f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
            Assert.That(stage.Level.Music, Is.Null);
        }

        [Test]
        public void TheConsoleHasTwo()
        {
            stage.Send("msound_playfile", WAVE);
            Assert.That(stage.Desk.Of(WAVE).Cue.Volume, Is.EqualTo(1f));
            Assert.That(stage.Desk.Of(WAVE).Cue.IsLooped, Is.False);
            stage.Send("msound_playfile", "other", "5");
            Assert.That(stage.Desk.Has("other"), Is.False);
            stage.Send("msound_stopfile", WAVE, "10");
            stage.Pass(0.5f);
            Assert.That(stage.Desk.Of(WAVE).Volume.Now, Is.EqualTo(0.5f).Within(0.03f));
            stage.Pass(0.6f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void WithoutWordsNothingHappens()
        {
            foreach (string command in new[]
            {
                "playsound", "loopsound", "stopsound", "stopsound_byedict", "stopsoundid", "cachesound", "setdoppler",
                "playlevelmusic",
            })
            {
                Assert.DoesNotThrow(() => stage.Say(command), command);
            }

            stage.Send("msound_playfile");
            stage.Send("msound_stopfile");
            Assert.That(stage.Desk.Sounds, Is.Empty);
            Assert.That(stage.Desk.Awaited, Is.Empty);
        }
    }
}
