using System.Numerics;
using NUnit.Framework;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>The angle of view: a scene's own, and the one that all share.</summary>
    public sealed class SceneLensTests
    {
        private const float HALF = 0.05f;
        private const float MOST = 0.1f;

        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);

        private static ScriptText Script(float field) => new ScriptText().Stands(0, HERE).Field(field).Lasts(0.5f);

        [Test]
        public void ASceneSetsTheAngleAndLeavesItSo()
        {
            SceneStage stage = new SceneStage().Write("first", Script(50f)).Enter();
            stage.Play("first");
            Assert.That(stage.Lens.Angle, Is.EqualTo(50f).Within(MOST));

            stage.Tick(12);
            Assert.That(stage.Held, Is.EqualTo(Holding.Things.None));
            Assert.That(stage.Lens.Angle, Is.EqualTo(50f).Within(MOST));
        }

        [Test]
        public void ASceneStartsWithTheAngleThatThereIs()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).Lasts(0.5f)).Enter();
            stage.Lens.Set(70f);
            stage.Play("first");
            stage.Tick(3);

            Assert.That((stage.Eye.FieldOfView, stage.Lens.Angle), Is.EqualTo((70f, 70f)));
        }

        [Test]
        public void BetweenTwoTicksItIsBetweenTheirAngles()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).Field(40f, 100f, 0.5f).Lasts(1f)).Enter();
            stage.Play("first");
            stage.Tick(3);
            Assert.That(stage.Eye.FieldOfView, Is.EqualTo(60f).Within(MOST));

            stage.Frame(HALF);
            Assert.That(stage.Eye.FieldOfView, Is.EqualTo(65f).Within(MOST));
            Assert.That(stage.Lens.Angle, Is.EqualTo(70f).Within(MOST));
        }

        [Test]
        public void OfSeveralScenesTheNewestSetsIt()
        {
            SceneStage stage = new SceneStage().Write("first", Script(50f)).Write("second", Script(60f)).Enter();
            stage.Play("first");
            stage.Play("second");
            stage.Tick(2);

            Assert.That(stage.Lens.Angle, Is.EqualTo(60f).Within(MOST));
        }

        [Test]
        public void AScriptBesideTheGameLeavesItAlone()
        {
            SceneStage stage = new SceneStage().Write("first", Script(50f)).Enter();
            stage.PlayBeside("first");
            stage.Tick(3);

            Assert.That(stage.Lens.Angle, Is.EqualTo(SceneStage.FIELD));
        }

        // The third and the fourth are partly inside of something.
        [TestCase("sphere_intro", true)]
        [TestCase("Sphere_Intro", true)]
        [TestCase("cinehive_scene1", false)]
        [TestCase("sphere3_2_ss", false)]
        [TestCase("first", false)]
        public void OnlyTheOpeningIsSeenAsInSpace(string name, bool isInSpace)
        {
            SceneStage stage = new SceneStage().Write(name.ToLowerInvariant(), Script(50f)).Enter();
            stage.Play(name);
            stage.Tick(2);

            Assert.That(stage.Eye.IsInSpace, Is.EqualTo(isInSpace));
        }

        [Test]
        public void ASkippedSceneLeavesItsLastAngle()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).Field(40f, 10f, 3f).Lasts(20f)).Enter();
            stage.Scenes.Play(new SceneOrder("first") { GlidesBack = true });
            stage.Scenes.Skip();
            stage.Tick(20);

            Assert.That(stage.Lens.Angle, Is.EqualTo(70f).Within(MOST));
        }
    }
}
