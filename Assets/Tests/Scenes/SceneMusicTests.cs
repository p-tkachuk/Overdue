using NUnit.Framework;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>
    /// The music of the level under scenes, which is mended when the player has chosen it. A scene is ten seconds long.
    /// </summary>
    public sealed class SceneMusicTests
    {
        private const string OWN = "soundcenter=music\\mp3\\waltz.mp3,1";
        private const string WALTZ = "once music\\mp3\\waltz.mp3 everywhere loud 1";
        private const int WHOLE = 101;

        private EffectStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new EffectStage();
            stage.Stage.Choices.MendsSceneMusic = true;
        }

        [Test]
        public void ItWaitsUnderASceneWithItsOwn()
        {
            stage.SayOfTheScene(OWN, 1f).Play(isScene: true);
            Assert.That(stage.Heard(), Is.EqualTo("music pauses"), "from the beginning on");
            stage.Tick(WHOLE - 2);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ));
            stage.Tick(2);
            Assert.That(stage.Heard(), Is.EqualTo("music goes on"));
        }

        [Test]
        public void WithoutTheChoiceItPlaysOn()
        {
            stage.Stage.Choices.MendsSceneMusic = false;
            stage.SayOfTheScene(OWN, 1f).Play(isScene: true).Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ));
        }

        [TestCase("soundcenter=sound\\dialog\\hello.mp3,1", "once sound\\dialog\\hello.mp3 everywhere loud 1")]
        [TestCase("soundcenter=musical.wav", "once musical.wav everywhere loud 1")]
        [TestCase("floor=0", "")]
        public void ItPlaysOnUnderASceneWithoutMusic(string order, string expected)
        {
            stage.SayOfTheScene(order).Play(isScene: true).Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo(expected));
        }

        [TestCase("pauselevelmusic", "music pauses")]
        [TestCase("resumelevelmusic", "music goes on")]
        public void ASceneThatSaysWhatItDoesIsLeftAlone(string order, string expected)
        {
            stage.SayOfTheScene(OWN).SayOfTheScene(order, 1f).Play(isScene: true).Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo($"{WALTZ}; {expected}"));
        }

        [Test]
        public void MusicThatWaitsAlreadyGoesOnWaiting()
        {
            stage.Kit.Parts.Music.Pause();
            stage.SayOfTheScene(OWN).Play(isScene: true).Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ));
        }

        [Test]
        public void AScriptBesideTheGameChangesNothing()
        {
            stage.SayOfTheScene(OWN).Play().Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ));
        }

        [Test]
        public void ItComesBackBehindTheLastOfAChain()
        {
            stage.Write("second");
            stage.SayOfTheScene(OWN);
            stage.Stage.Enter();
            stage.Stage.Dialogs.Say("chainscripts first second");
            stage.Heard();
            stage.Write(EffectStage.NAME).Stage.Play(EffectStage.NAME);
            stage.Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo($"music pauses; {WALTZ}"));
            stage.Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo("music goes on"));
        }

        [Test]
        public void ItComesBackBehindTheLastOfTwoThatOverlap()
        {
            stage.SayOfTheScene(OWN, 1f).Write("second").Play(isScene: true).Tick(WHOLE / 2);
            stage.Stage.Play("second");
            stage.Heard();
            stage.Tick(WHOLE - WHOLE / 2);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ), "the first is over");
            stage.Tick(WHOLE / 2);
            Assert.That(stage.Heard(), Is.EqualTo("music goes on"));
        }

        [Test]
        public void WhoeverSilencesItMeanwhileGivesItBackHimself()
        {
            stage.SayOfTheScene(OWN, 1f).Play(isScene: true);
            stage.Kit.Parts.Music.Pause();
            stage.Heard();
            stage.Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ));
        }

        [Test]
        public void OneThatIsKnownAndSilencesItLateGivesItBack()
        {
            stage.SayOfTheScene("pauselevelmusic", 5f);
            Assert.That(HeardIn("limbus_scene86"), Is.EqualTo("music pauses; music pauses; music goes on"));
        }

        [Test]
        public void ItComesBackWhenTheSceneIsSkipped()
        {
            stage.SayOfTheScene(OWN, 1f).Play(isScene: true).Heard();
            stage.Stage.Scenes.Skip();
            Assert.That(stage.Heard(), Is.EqualTo("music goes on"));
        }

        [Test]
        public void ItComesBackWhenTheLevelIsLeft()
        {
            stage.SayOfTheScene(OWN, 1f).Play(isScene: true).Heard();
            stage.Stage.Scenes.Leave();
            Assert.That(stage.Heard(), Is.EqualTo("music goes on"));
        }

        [Test]
        public void ABattleThatBeginsWithTheSceneKeepsIt()
        {
            stage.SayOfTheScene(OWN, 1f).Play(isScene: true).Heard();
            stage.Stage.Scenes.Fight = new SceneFight(stage.Stage.Said);
            stage.Tick(WHOLE);
            Assert.That(stage.Heard(), Is.EqualTo(WALTZ));
        }

        [TestCase(true, "music pauses; music goes on")]
        [TestCase(false, "music pauses")]
        public void OneThatForgetsToGiveItBackDoesSo(bool isOn, string expected)
        {
            stage.Stage.Choices.MendsSceneMusic = isOn;
            stage.SayOfTheScene("pauselevelmusic", 1f);
            Assert.That(HeardIn("rowdys_scene91"), Is.EqualTo(expected));
        }

        [TestCase(true, "music pauses; music goes on")]
        [TestCase(false, "")]
        public void ItWaitsUnderOneThatIsKnownToBePlayedWithoutMusic(bool isOn, string expected)
        {
            stage.Stage.Choices.MendsSceneMusic = isOn;
            Assert.That(HeardIn("limbus_scene86"), Is.EqualTo(expected));
        }

        // All that is heard in a scene of that name.
        private string HeardIn(string name)
        {
            stage.Write(name).Stage.Enter();
            stage.Heard();
            stage.Stage.Play(name);
            return stage.Tick(WHOLE).Heard();
        }
    }
}
