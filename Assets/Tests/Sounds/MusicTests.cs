using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Tracks that come, go, pause and come back.</summary>
    public sealed class MusicTests
    {
        private const float NEARLY = 0.03f;

        private VoiceStage stage;

        [SetUp]
        public void Begin() => stage = new VoiceStage();

        [Test]
        public void ATrackComesWithinTwoSeconds()
        {
            stage.Music.Play("Mp3/town.mp3", 0.8f);
            stage.Frame();
            DeskSound track = stage.Desk.Of("Mp3/town.mp3");
            Assert.That(track.Cue.Kind, Is.EqualTo(SoundKind.Music));
            Assert.That(track.Cue.Source, Is.Null);
            Assert.That(track.Cue.Place, Is.Null);
            Assert.That(track.Cue.IsLooped, Is.True);
            Assert.That(track.Volume.Now, Is.EqualTo(0f).Within(NEARLY));
            stage.Pass(0.5f);
            Assert.That(track.Volume.Now, Is.EqualTo(0.2f).Within(NEARLY));
            stage.Pass(1f);
            Assert.That(track.Volume.Now, Is.EqualTo(0.6f).Within(NEARLY));
            stage.Pass(1f);
            Assert.That(track.Volume.Now, Is.EqualTo(0.8f).Within(0.001f));
            stage.Pass(5f);
            Assert.That(track.Volume.Now, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(track.At, Is.EqualTo(7.5f).Within(NEARLY), "how far on it is");
        }

        [Test]
        public void TheOneBeforeGoesAtTheSameTime()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            DeskSound town = stage.Desk.Of("town");
            stage.Music.Play("harbour", 0.5f);
            stage.Pass(1f);
            Assert.That(town.Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
            Assert.That(stage.Desk.Of("harbour").Volume.Now, Is.EqualTo(0.25f).Within(NEARLY));
            stage.Pass(1.1f);
            Assert.That(stage.Desk.Has("town"), Is.False, "it is over");
            Assert.That(stage.Desk.Of("harbour").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
        }

        [Test]
        public void ATrackWaitsUntilItGoesOnOrAnotherBegins()
        {
            stage.Music.Pause();
            Assert.That(stage.Music.IsPaused, Is.False, "without a track");
            stage.Music.Play("town");
            stage.Music.Pause();
            Assert.That(stage.Music.IsPaused, Is.True, "at once");
            stage.Music.Resume();
            Assert.That(stage.Music.IsPaused, Is.False);
            stage.Music.Pause();
            stage.Music.Play("harbour");
            Assert.That(stage.Music.IsPaused, Is.False, "with another one");
            Assert.That(stage.Music.Pauses, Is.EqualTo(3), "all that were asked for");
        }

        [Test]
        public void ItGoesFromAsLoudAsItIs()
        {
            stage.Music.Play("town");
            stage.Pass(0.6f);
            stage.Music.Play("harbour");
            DeskSound town = stage.Desk.Of("town");
            float loudest = 0f;
            stage.Pass(0.5f, () => loudest = System.Math.Max(loudest, town.Volume.Now));
            Assert.That(loudest, Is.LessThan(0.3f + NEARLY));
            Assert.That(stage.Desk.Has("town"));
            stage.Pass(0.2f);
            Assert.That(stage.Desk.Has("town"), Is.False, "It goes as fast as it came.");
        }

        [Test]
        public void TheSameOneBeginsAnew()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Play("town");
            stage.Pass(1f);
            Assert.That(stage.Desk.Sounds.Count, Is.EqualTo(2));
            stage.Pass(1.1f);
            Assert.That(stage.Desk.Of("town").At, Is.EqualTo(2.1f).Within(NEARLY));
        }

        [TestCase("")]
        [TestCase("gone")]
        public void WithoutANewOneTheOldOneGoesAllTheSame(string name)
        {
            stage.Desk.Missing.Add("gone");
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Play(name);
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
            stage.Pass(1.1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void ItEnds()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.End();
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
            stage.Pass(1.1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
            stage.Music.Resume();
            stage.Pass(1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void InAPauseItStandsStill()
        {
            stage.Music.Play("town", 0.6f);
            stage.Pass(4f);
            DeskSound town = stage.Desk.Of("town");
            stage.Music.Pause();
            stage.Pass(1f);
            Assert.That(town.Volume.Now, Is.EqualTo(0.3f).Within(NEARLY), "half way there");
            stage.Pass(1.1f);
            Assert.That(town.Volume.Now, Is.EqualTo(0f));
            float at = town.At;
            Assert.That(at, Is.EqualTo(6f).Within(0.1f));
            stage.Pass(5f);
            Assert.That(stage.Desk.Of("town").At, Is.EqualTo(at).Within(0.001f), "it waits");
            stage.Music.Resume();
            stage.Pass(1f);
            Assert.That(town.Volume.Now, Is.EqualTo(0.3f).Within(NEARLY));
            Assert.That(town.At, Is.EqualTo(at + 1f).Within(NEARLY), "it goes on from there");
            stage.Pass(1.1f);
            Assert.That(town.Volume.Now, Is.EqualTo(0.6f).Within(0.001f));
        }

        [Test]
        public void ItComesBackFromHalfTheWay()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(1f);
            stage.Music.Resume();
            stage.Pass(0.5f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.75f).Within(NEARLY));
            stage.Pass(0.6f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void PausedTwiceIsAsOnce()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(1f);
            stage.Music.Pause();
            stage.Pass(0.5f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.25f).Within(NEARLY));
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(1f, () => Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0f)));
            stage.Music.Resume();
            stage.Pass(2.1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void AskedForInAPauseItIsHeard()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(3f);
            stage.Music.Play("harbour");
            bool isHeard = false;
            stage.Pass(3f, () => isHeard |= stage.Desk.Has("town") && stage.Desk.Of("town").Volume.Now > 0f);
            Assert.That(isHeard, Is.False, "the one that waited");
            Assert.That(stage.Desk.Has("town"), Is.False);
            Assert.That(stage.Desk.Of("harbour").Volume.Now, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void PausedAsSoonAsItIsAskedForItIsNotHeard()
        {
            stage.Music.Play("town");
            stage.Music.Pause();
            stage.Pass(3f, () => Assert.That(stage.Desk.Of("town").Volume.Now, Is.LessThan(NEARLY)));
            stage.Music.Resume();
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
            Assert.That(stage.Desk.Of("town").At, Is.EqualTo(1f).Within(0.05f), "from its beginning");
        }

        [Test]
        public void WithoutATrackNothingPauses()
        {
            stage.Music.Pause();
            stage.Music.Resume();
            stage.Music.Pause();
            stage.Pass(0.5f);
            stage.Music.Play("town");
            stage.Pass(2.1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ALongFrameTakesOnlyATenthOfASecond()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Frame(5f);
            stage.Frame();
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.95f).Within(NEARLY));
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.45f).Within(NEARLY));
            stage.Music.Resume();
            stage.Frame(5f);
            stage.Frame();
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
        }

        [Test]
        public void AMenuDoesNotStopIt()
        {
            stage.Music.Play("town");
            stage.Pass(2.1f, null, Halt.Game);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
            stage.Music.Pause();
            stage.Pass(1f, null, Halt.Game);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
        }

        [Test]
        public void WhenAllStandsStillItDoesToo()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(1f);
            stage.Pass(5f, null, Halt.All);
            stage.Music.Resume();
            stage.Pass(0.5f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.75f).Within(NEARLY));
        }

        [Test]
        public void OnceIsOnce()
        {
            stage.Desk.Lengths["won"] = 4f;
            stage.Battle.Play("won", 0.5f, false);
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("won").Cue.IsLooped, Is.False);
            Assert.That(stage.Desk.Of("won").Volume.Now, Is.EqualTo(0.5f).Within(0.001f));
            stage.Pass(1.1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
            stage.Battle.Pause();
            stage.Battle.Resume();
            stage.Pass(1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void TwoPlacesDoNotMindEachOther()
        {
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Battle.Play("fight", 0.7f);
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("fight").Volume.Now, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0f));
            stage.Battle.End();
            stage.Music.Resume();
            stage.Pass(3f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
            Assert.That(stage.Desk.Sounds.Count, Is.EqualTo(1));
        }

        [Test]
        public void ABattlesTrackIsThereAtOnceAndGoesInItsOwnTime()
        {
            stage.Battle.Play("fight", 0.6f);
            DeskSound fight = stage.Desk.Of("fight");
            Assert.That(fight.Volume.Now, Is.EqualTo(0.6f));
            stage.Frame();
            Assert.That(fight.Volume.Now, Is.EqualTo(0.6f));
            stage.Pass(1f);
            stage.Battle.Play("won", 0.8f, false);
            Assert.That(stage.Desk.Of("won").Volume.Now, Is.EqualTo(0.8f));
            stage.Pass(0.75f);
            Assert.That(fight.Volume.Now, Is.EqualTo(0.3f).Within(NEARLY));
            Assert.That(stage.Desk.Of("won").Volume.Now, Is.EqualTo(0.8f));
            stage.Pass(0.8f);
            Assert.That(stage.Desk.Has("fight"), Is.False);
            Assert.That(stage.Desk.Has("won"));
        }

        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(3f)]
        public void ItEndsInTheTimeThatIsAskedFor(float seconds)
        {
            stage.Battle.Play("fight", 0.6f);
            stage.Pass(1f);
            DeskSound fight = stage.Desk.Of("fight");
            stage.Battle.End(seconds);
            stage.Frame();
            Assert.That(stage.Desk.Has("fight"), Is.EqualTo(seconds > 0f));
            stage.Pass(seconds / 2f);
            Assert.That(seconds == 0f ? 0.3f : fight.Volume.Now, Is.EqualTo(0.3f).Within(NEARLY));
            stage.Pass(seconds / 2f + 0.1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
            stage.Battle.Play("next");
            stage.Pass(1f);
            stage.Battle.End();
            stage.Pass(1.4f);
            Assert.That(stage.Desk.Has("next"), Is.True, "The time was for once.");
            stage.Pass(0.2f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void OnlyWhatIsLeftOfItHasToGo()
        {
            stage.Music.Play("town");
            stage.Pass(1f);
            stage.Music.End(1f);
            stage.Pass(0.4f);
            Assert.That(stage.Desk.Has("town"), Is.True);
            stage.Pass(0.2f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void ABattlesTrackComesBackAtOnce()
        {
            stage.Battle.Play("fight", 0.6f);
            stage.Pass(1f);
            stage.Battle.Pause();
            stage.Pass(0.75f);
            DeskSound fight = stage.Desk.Of("fight");
            Assert.That(fight.Volume.Now, Is.EqualTo(0.3f).Within(NEARLY));
            stage.Pass(1f);
            Assert.That(fight.Volume.Now, Is.EqualTo(0f));
            stage.Battle.Resume();
            stage.Frame();
            Assert.That(fight.Volume.Now, Is.EqualTo(0.6f).Within(0.001f));
        }
    }
}
