using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How levels come and go, and what is read ahead for them.</summary>
    public sealed class SoundLevelTests
    {
        private SoundStage stage;

        [SetUp]
        public void SetUp() => stage = new SoundStage();

        [Test]
        public void OnlyTheMusicOutlastsALevel()
        {
            Entity cook = stage.AddHum("hum", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("clang", cook, 1f, 1f, 1, true));
            stage.Sounds.Play(new SoundCue("drip", Vector3.Zero, 1f));
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            int song = stage.Sounds.Play(SoundCue.Everywhere("song.mp3", 1f, true, SoundKind.Music));
            stage.Pass(0.5f);
            HeardSound heard = stage.Of("song.mp3");
            stage.Sounds.Leave();
            stage.BeginLevel();
            stage.Frame(0.02f, hasLevel: false);
            Assert.That(stage.Only, Is.SameAs(heard));
            Assert.That(stage.Part.IsHeard(song));
            Assert.That(heard.At, Is.EqualTo(0.5f).Within(0.03f));
            Assert.That(stage.Part.Find(cook, 1), Is.Zero);
            stage.AddHum("buzz", Vector3.Zero);
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("buzz song.mp3"));
        }

        [Test]
        public void ANewLevelEndsTheOneBefore()
        {
            stage.AddHum("hum", Vector3.Zero);
            Entity bell = stage.Add("target_speaker", Vector3.Zero, "noise", "bell", "wait", "1");
            bell.Mover = new Motion { IsOn = true };
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Pass(0.05f);
            stage.BeginLevel();
            stage.AddHum("buzz", Vector3.Zero);
            stage.Pass(2f, () => Assert.That(stage.Names, Is.EqualTo("buzz")));
        }

        [Test]
        public void ItIsHeardWithoutALevelToo()
        {
            stage.Sounds.Leave();
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Sounds.Play(new SoundCue("drip", new Vector3(0f, 687.5f, 0f), 1f, isLooped: true));
            stage.Frame(hasLevel: false);
            Assert.That(stage.Names, Is.EqualTo("click drip"));
            Assert.That(stage.Of("drip").Loudness, Is.EqualTo(0.5f).Within(SoundStage.NEARLY));
            stage.Frame(0.02f, hasLevel: false);
            stage.Frame(0.5f, hasLevel: false);
            stage.Frame(0.6f, hasLevel: false);
            Assert.That(stage.Names, Is.EqualTo("drip"));
            stage.Sounds.Leave();
            stage.Frame(0.02f, hasLevel: false);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void SofterStaysSofterInTheNextLevel()
        {
            stage.Sounds.Dim(0.5f, 0f);
            stage.Frame();
            stage.Sounds.Leave();
            stage.BeginLevel();
            stage.AddHum("hum", Vector3.Zero, "volume", "1");
            stage.Frame(0.02f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.5f).Within(SoundStage.NEARLY));
        }

        [Test]
        public void ALevelIsAskedForAhead()
        {
            stage.AddHum("hum", Vector3.Zero);
            stage.Add("func_door", Vector3.Zero, "noise", "creak;crack", "noise2", "slam");
            stage.Add("target_speaker", Vector3.Zero, "noise", "bell", "wait", "2");
            stage.Add("light", Vector3.Zero, "noise", string.Empty);
            stage.Part.Ahead(stage.Level);
            Assert.That(stage.Store.Awaited, Is.SupersetOf(new[] { "hum", "creak", "crack", "slam", "bell" }));
            Assert.That(stage.Store.Awaited, Has.None.Empty);
            var steps = stage.Store.Awaited.Where(name => name.StartsWith("player/footsteps/")).Distinct().ToList();
            foreach (string kind in
                "wood metal stone carpet ice snow hollow puddle gravel leaves grass sand water default grumpos".Split())
            {
                for (int number = 1; number <= 3; number++)
                {
                    Assert.That(steps, Does.Contain($"player/footsteps/wk_{kind}_0{number}.wav"));
                }
            }

            Assert.That(steps, Does.Contain("player/footsteps/wk_pal_01.wav"));
            Assert.That(steps, Does.Contain("player/footsteps/wk_democratus_01.wav"));
        }

        [Test]
        public void PackedSoundsAreUnpackedAhead()
        {
            stage.Store.IsReady = false;
            stage.Sounds.Ahead("word.mp3");
            stage.Sounds.Ahead("click");
            stage.Sounds.Ahead("nothing.mp3");
            Assert.That(stage.Store.Awaited, Does.Contain("word.mp3").And.Contain("click"));
            stage.Pass(0.2f, () => Assert.That(stage.Heard.Soon, Is.Empty));
            stage.Store.IsReady = true;
            int times = 0;
            stage.Pass(1f, () => times += stage.Heard.Soon.Count(sound => sound.Name == "word.mp3"));
            Assert.That(times, Is.EqualTo(1));
            stage.Pass(1f, () => Assert.That(stage.Heard.Soon, Is.Empty));
        }

        [Test]
        public void WrongWordsBreakNothing()
        {
            Entity bell = stage.Add(
                "target_speaker", Vector3.Zero, "noise", "bell", "wait", "often", "random", "-3", "volume",
                string.Empty);
            bell.Mover = new Motion { IsOn = true };
            Entity other = stage.Add("target_speaker", Vector3.Zero, "noise", "nothing", "wait", "1");
            other.Mover = new Motion { IsOn = true };
            stage.Level.Entities[0].Hum = ":/";
            stage.Store.Lasts(":/", 1f);
            stage.Pass(3f);
            Assert.That(stage.CountOf("bell"), Is.Zero);
        }
    }
}
