using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What a level's record knows of its music, and what goes on from one level to the next.</summary>
    public sealed class LevelMusicTests
    {
        private VoiceStage stage;

        [SetUp]
        public void Begin() => stage = new VoiceStage();

        [Test]
        public void TheRecordSaysWhatPlays()
        {
            stage.Music.Enter(stage.Level);
            Assert.That(stage.Level.Music, Is.Null);
            stage.Music.Play("MP3/Town.mp3", 0.5f);
            Assert.That(stage.Level.Music, Is.EqualTo("MP3/Town.mp3"));
            stage.Pass(1f);
            stage.Music.Pause();
            stage.Pass(3f);
            Assert.That(stage.Level.Music, Is.EqualTo("MP3/Town.mp3"), "in a pause");
            stage.Music.Play("mp3/harbour.mp3");
            stage.Frame();
            Assert.That(stage.Level.Music, Is.EqualTo("mp3/harbour.mp3"));
            stage.Music.Play("");
            stage.Frame();
            Assert.That(stage.Level.Music, Is.Null);
        }

        [Test]
        public void TheEndIsInTheRecordToo()
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town");
            stage.Pass(1f);
            stage.Music.End();
            stage.Frame();
            Assert.That(stage.Level.Music, Is.Null);
        }

        [Test]
        public void ALevelThatAsksForNoneKeepsWhatPlays()
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town", 0.5f);
            stage.Pass(3f);
            stage.Music.Leave();
            stage.Pass(1f);
            stage.Level = VoiceStage.NewLevel();
            stage.Music.Enter(stage.Level);
            Assert.That(stage.Level.Music, Is.EqualTo("town"));
            stage.Pass(1f);
            DeskSound town = stage.Desk.Of("town");
            Assert.That(town.At, Is.EqualTo(5f).Within(0.05f));
            Assert.That(town.Volume.Now, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void APauseGoesOnIntoTheNextLevel()
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(3f);
            stage.Music.Leave();
            stage.Level = VoiceStage.NewLevel();
            stage.Music.Enter(stage.Level);
            stage.Pass(1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(0f));
            Assert.That(stage.Level.Music, Is.EqualTo("town"));
            stage.Music.Resume();
            stage.Pass(2.1f);
            Assert.That(stage.Desk.Of("town").Volume.Now, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void AfterItsEndTheNextLevelHasNone()
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town");
            stage.Pass(3f);
            stage.Music.End();
            stage.Music.Leave();
            stage.Level = VoiceStage.NewLevel();
            stage.Music.Enter(stage.Level);
            Assert.That(stage.Level.Music, Is.Null);
        }

        [Test]
        public void WhatIsOverByItselfDoesNotGoOnInTheNextLevel()
        {
            stage.Desk.Lengths["won"] = 2f;
            stage.Music.Enter(stage.Level);
            stage.Music.Play("won", 1f, false);
            stage.Pass(3f);
            stage.Music.Leave();
            stage.Level = VoiceStage.NewLevel();
            stage.Music.Enter(stage.Level);
            Assert.That(stage.Level.Music, Is.Null);
        }

        [TestCase("harbour")]
        [TestCase("town")]
        public void ALevelWithMusicBeginsWithIt(string name)
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town", 0.5f);
            stage.Pass(3f);
            stage.Music.Pause();
            stage.Pass(3f);
            stage.Music.Leave();
            stage.Level = VoiceStage.NewLevel();
            stage.Level.Music = name;
            stage.Music.Enter(stage.Level);
            stage.Pass(3f);
            Assert.That(stage.Desk.Sounds.Count, Is.EqualTo(1));
            DeskSound track = stage.Desk.Of(name);
            Assert.That(track.Volume.Now, Is.EqualTo(1f).Within(0.001f));
            Assert.That(track.At, Is.EqualTo(3f).Within(0.05f), "from its beginning");
            Assert.That(stage.Level.Music, Is.EqualTo(name));
        }

        [Test]
        public void ALevelThatWasLeftIsNotWrittenInto()
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town");
            stage.Pass(1f);
            stage.Music.Leave();
            stage.Music.Play("harbour");
            stage.Pass(3f);
            Assert.That(stage.Level.Music, Is.EqualTo("town"));
            Assert.That(stage.Desk.Of("harbour").Volume.Now, Is.EqualTo(1f).Within(0.001f), "also without a level");
        }

        [Test]
        public void ABattleHasNoRecord()
        {
            stage.Music.Enter(stage.Level);
            stage.Music.Play("town");
            stage.Battle.Play("fight");
            stage.Pass(1f);
            Assert.That(stage.Level.Music, Is.EqualTo("town"));
        }
    }
}
