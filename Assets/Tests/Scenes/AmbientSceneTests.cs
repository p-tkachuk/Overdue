using NUnit.Framework;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>The names of what plays beside the game, which a save has.</summary>
    public sealed class AmbientSceneTests
    {
        private static readonly ScriptText SHORT = new ScriptText()
            .Orders((0f, "sequence=1:1"), (0.5f, "sequence=1:2"));
        private static readonly ScriptText LONG = new ScriptText().Orders((0f, "sequence=2:1"), (9f, "sequence=2:2"));

        [Test]
        public void TheRecordHasThemTheNewestFirst()
        {
            SceneStage stage = new SceneStage()
                .Write("first", SHORT).Write("second", LONG).Write("third", LONG).Write("fourth", LONG).Enter();
            stage.PlayBeside("first");
            stage.PlayBeside("Second");
            stage.Play("third");
            IScene last = stage.PlayBeside("fourth");
            Assert.That(stage.Level.AmbientScenes, Is.EqualTo(new[] { "fourth", "Second", "first" }));

            stage.Tick(6);
            Assert.That(stage.Level.AmbientScenes, Is.EqualTo(new[] { "fourth", "Second" }));
            last.Stop();
            Assert.That(stage.Level.AmbientScenes, Is.EqualTo(new[] { "Second" }));
        }

        [Test]
        public void ALevelBeginsWithThoseItHas()
        {
            SceneStage stage = new SceneStage("second", "gone", "first").Write("first", SHORT).Write("second", LONG);
            stage.Enter();
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 2:1"));
            Assert.That(stage.Level.AmbientScenes, Is.EqualTo(new[] { "second", "first" }));

            stage.Tick(6);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:2; entry 1:1"), "They go round.");
        }

        [Test]
        public void OneThatTakesOverHasThePlaceOfTheOneBefore()
        {
            SceneStage stage = new SceneStage()
                .Write("first", SHORT).Write("second", LONG).Write("third", LONG).Enter();
            stage.Dialogs.Say("chainscripts first third");
            stage.PlayBeside("first");
            stage.PlayBeside("second");
            stage.Tick(6);

            Assert.That(stage.Level.AmbientScenes, Is.EqualTo(new[] { "second", "third" }));
        }
    }
}
