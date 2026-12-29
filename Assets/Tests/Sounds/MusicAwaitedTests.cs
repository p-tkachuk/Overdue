using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>A track whose file is still being read holds nobody up: it begins when it is there.</summary>
    public sealed class MusicAwaitedTests
    {
        private const float NEARLY = 0.03f;

        private VoiceStage stage;

        [SetUp]
        public void Begin() => stage = new VoiceStage();

        [Test]
        public void ATrackThatIsStillBeingReadBeginsWhenItIsThere()
        {
            stage.Desk.Unread.Add("harbour");
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Play("harbour");
            stage.Pass(1f);
            Assert.That(stage.Desk.Awaited, Is.EqualTo(new[] { "harbour" }));
            Assert.That(stage.Desk.Has("harbour"), Is.False);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY), "it goes meanwhile");
            stage.Desk.Unread.Clear();
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("harbour").Volume.Now, Is.EqualTo(0.5f).Within(NEARLY));
        }

        [Test]
        public void OneThatIsStillBeingReadGivesWayToTheNext()
        {
            stage.Desk.Unread.Add("town");
            stage.Music.Play("town");
            stage.Music.Play("harbour");
            stage.Desk.Unread.Clear();
            stage.Pass(1f);
            Assert.That(stage.Desk.Has("town"), Is.False);
            Assert.That(stage.Desk.Has("harbour"), Is.True);
        }

        [Test]
        public void OneThatIsStillBeingReadCanEnd()
        {
            stage.Desk.Unread.Add("town");
            stage.Music.Play("town");
            stage.Music.End();
            stage.Desk.Unread.Clear();
            stage.Pass(1f);
            Assert.That(stage.Desk.Sounds, Is.Empty);
        }

        [Test]
        public void OneThatIsPausedWhileItIsBeingReadWaits()
        {
            stage.Desk.Unread.Add("fight");
            stage.Battle.Play("fight", 0.6f);
            stage.Battle.Pause();
            stage.Desk.Unread.Clear();
            stage.Pass(1f);
            Assert.That(stage.Battle.IsPaused, Is.True);
            Assert.That(stage.Desk.Of("fight").Volume.Now, Is.EqualTo(0f));
            Assert.That(stage.Desk.Of("fight").At, Is.EqualTo(0f).Within(NEARLY), "it has not gone on");
            stage.Battle.Resume();
            stage.Frame();
            Assert.That(stage.Desk.Of("fight").Volume.Now, Is.EqualTo(0.6f).Within(0.001f));
        }
    }
}
