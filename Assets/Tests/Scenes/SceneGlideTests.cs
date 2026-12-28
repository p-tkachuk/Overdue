using System.Numerics;
using NUnit.Framework;
using Overdue.Cutscenes;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Scenes;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>The way back from a scene's view to the player's.</summary>
    public sealed class SceneGlideTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);

        // The camera looks along +X, as the actor it looks at stands there.
        private static readonly ScriptText STANDS = new ScriptText()
            .Stands(0, HERE).Stands(1, HERE + new Vector3(500f, 0f, 0f)).LooksAt(0, 1).Field(60f).Lasts(0.5f);

        private int runs;

        private IScene PlayGliding(SceneStage stage)
        {
            runs = 0;
            return stage.Scenes.Play(new SceneOrder("first") { GlidesBack = true, Then = () => runs++ });
        }

        [Test]
        public void TheViewGoesFromTheCameraToThePlayersView()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            PlayGliding(stage);
            stage.Tick(4);
            SceneStage.AreNear(stage.Eye, new Eye(HERE, Vector3.Zero, 60f));

            stage.Tick();
            float before = Vector3.Distance(stage.Eye.Place, HERE);
            for (int tick = 0; tick < 10; tick++)
            {
                stage.Tick();
                float now = Vector3.Distance(stage.Eye.Place, HERE);
                Assert.That(now, Is.GreaterThan(before));
                Assert.That(stage.Eye.FieldOfView, Is.EqualTo(60f).Within(0.1f));
                before = now;
            }

            Assert.That(Vector3.Distance(stage.Eye.Place, SceneStage.BEHIND.Place), Is.LessThan(50f));
        }

        [TestCase(0.1f)]
        [TestCase(1f / 60f)]
        public void ItTakesOneSecondAndAFifthAndThenTheSceneIsOver(float frame)
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            IScene scene = PlayGliding(stage);
            stage.Tick(5);
            float seconds = 0f;
            while (scene.IsPlaying && seconds < 5f)
            {
                Assert.That((runs, stage.Held), Is.EqualTo((0, Things.Leader | Things.View | Things.Pointer)));
                stage.Frame(frame);
                seconds += frame;
            }

            Assert.That(seconds, Is.EqualTo(1.2f).Within(0.21f));
            Assert.That((runs, stage.Held), Is.EqualTo((1, Things.None)));
        }

        [Test]
        public void ItLooksAlongTheWayToTheMovingPoint()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            stage.View.Behind = new Eye(HERE, new Vector3(0f, 60f, 0f), 90f);
            PlayGliding(stage);
            stage.Tick(5);
            float yaw = 0f;
            for (int tick = 0; tick < 10; tick++)
            {
                stage.Tick();
                Assert.That(stage.Eye.Angles.Y, Is.GreaterThan(yaw));
                SceneStage.AreNear(stage.Eye.Place, HERE);
                yaw = stage.Eye.Angles.Y;
            }

            Assert.That(yaw, Is.InRange(50f, 60.1f));
        }

        [Test]
        public void ItIsTheGlideThatGoesOnAsTheCameraMovedWithPointsFarAhead()
        {
            const float AHEAD = 1024f;
            ScriptText moves = new ScriptText().Walks(0, HERE, HERE + new Vector3(100f, 0f, 0f), 0.5f)
                .Walks(1, HERE + new Vector3(500f, 0f, 0f), HERE + new Vector3(500f, 200f, 0f), 0.5f).LooksAt(0, 1)
                .Field(60f);
            var behind = new Eye(HERE + new Vector3(0f, -300f, 100f), new Vector3(20f, 120f, 0f), 90f);
            SceneStage stage = new SceneStage().Write("first", moves).Enter();
            stage.View.Behind = behind;
            PlayGliding(stage);
            stage.Tick(5);

            // The same script and the same glide by themselves.
            ICutscenes cutscenes = ScenesUnderTest.Cutscenes();
            View ViewOf(Vector3 place, Vector3 angles) =>
                new View(place, place + cutscenes.DirectionOf(angles) * AHEAD);
            IPlayback script = cutscenes.Read(moves.ToBytes()).Play();
            script.Start(SceneStage.ATFIRST.Place, SceneStage.ATFIRST.Angles, SceneStage.FIELD);
            while (script.Step(CutsceneLimits.TICK))
            {
            }

            IGlide glide = cutscenes.Glide(
                ViewOf(script.PlaceOf(0), script.AnglesOf(0)), ViewOf(behind.Place, behind.Angles), script.CameraRate,
                script.LookRate);
            for (int tick = 0; tick < 9; tick++)
            {
                glide.Step(Clock.TICK);
                View now = glide.Now;
                SceneStage.AreNear(stage.Eye, new Eye(now.Place, cutscenes.AnglesOf(now.Look - now.Place), 60f));
                stage.Tick();
            }
        }

        [Test]
        public void ThePlayersViewIsPutBehindHimBefore()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            stage.Console.Add("cam_restore", _ => { });
            PlayGliding(stage);
            stage.Tick(4);
            Assert.That(stage.Hear(), Is.EqualTo(""));

            stage.Tick();
            Assert.That(stage.Hear(), Is.EqualTo("now cam_restore; center; zip"));
        }

        [Test]
        public void ALineThatNobodyKnowsIsNotRun()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            PlayGliding(stage);
            stage.Tick(5);

            Assert.That(stage.Hear(), Is.EqualTo("center; zip"));
        }

        [Test]
        public void AllButTheLeaderAreLetGoAsItBegins()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).Stands(1, HERE).Stands(2, HERE)
                    .Orders(1, (0f, "linkent=9:1,2")).Orders(2, (0f, "linkent=PlayerChar0,2")).Lasts(0.5f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", Vector3.Zero);
            PlayGliding(stage);
            stage.Tick(6);
            Assert.That((clerk.Driver, stage.Leader.Driver), Is.EqualTo((Driver.Nobody, Driver.Scene)));
            SceneStage.AreNear(stage.Leader.Place, HERE);

            stage.Tick(12);
            Assert.That(stage.Leader.Driver, Is.EqualTo(Driver.Nobody));
            SceneStage.AreNear(stage.Leader.Place, HERE);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void WithoutALeaderOrOutOfHisEyesThereIsNoWayBack(bool isLeft, bool isFromHisEyes)
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            stage.Level.Leader = isLeft ? null : stage.Leader;
            stage.View.IsFromHisEyes = isFromHisEyes;
            IScene scene = PlayGliding(stage);
            stage.Tick(5);

            Assert.That((scene.IsPlaying, runs, stage.Held, stage.Hear()), Is.EqualTo((false, 1, Things.None, "")));
        }

        [Test]
        public void ItGoesToTheViewOfWhoHasItNext()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            var place = new Vector3(-700f, 0f, 0f);
            PlayGliding(stage);
            stage.Tick(2);
            stage.Holds.Take(Holder.Battle, Things.View);
            stage.Views[Holder.Battle] = new Eye(place, Vector3.Zero, 90f);
            stage.Tick(14);

            Assert.That(Vector3.Distance(stage.Eye.Place, place), Is.LessThan(60f));
        }

        [Test]
        public void WhoHasTheViewIsToldBeforeTheGlideGoesThere()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            var place = new Vector3(-700f, 0f, 0f);
            stage.Console.Add("cam_restore", _ => { });
            stage.Holds.Take(Holder.Battle, Things.View);
            stage.Views[Holder.Battle] = new Eye(-place, Vector3.Zero, 90f);
            stage.Scenes.GlidingBack = () =>
            {
                stage.Said.Add("glides");
                stage.Views[Holder.Battle] = new Eye(place, Vector3.Zero, 90f);
            };
            PlayGliding(stage);
            stage.Tick(4);
            Assert.That(stage.Hear(), Is.EqualTo(""));

            stage.Tick(12);
            Assert.That(stage.Hear(), Is.EqualTo("now cam_restore; glides; center; zip"));
            Assert.That(Vector3.Distance(stage.Eye.Place, place), Is.LessThan(60f));
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void NobodyIsToldOfASceneThatIsOverAtOnce(bool glides, bool isStopped)
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            stage.Scenes.GlidingBack = () => stage.Said.Add("glides");
            stage.Console.Add("cam_restore", _ => stage.Dialogs.Say("stopscene *"));
            IScene scene = stage.Scenes.Play(new SceneOrder("first") { GlidesBack = glides });
            stage.Tick(6);

            Assert.That((scene.IsPlaying, stage.Hear()), Is.EqualTo((false, isStopped ? "now cam_restore" : "")));
        }

        [Test]
        public void ItCanBeStopped()
        {
            SceneStage stage = new SceneStage().Write("first", STANDS).Enter();
            IScene scene = PlayGliding(stage);
            stage.Tick(8);
            stage.Dialogs.Say("stopscene *");
            stage.Tick(14);

            Assert.That((scene.IsPlaying, runs, stage.Held), Is.EqualTo((false, 0, Things.None)));
        }

        [Test]
        public void ASceneThatBeginsMeanwhileIsSeenAndTheOtherStillEnds()
        {
            SceneStage stage = new SceneStage()
                .Write("first", STANDS).Write("second", new ScriptText().Stands(0, -HERE).Lasts(4f)).Enter();
            IScene scene = PlayGliding(stage);
            stage.Tick(7);
            stage.Play("second");
            stage.Tick(4);
            SceneStage.AreNear(stage.Eye.Place, -HERE);

            stage.Tick(12);
            Assert.That((scene.IsPlaying, runs), Is.EqualTo((false, 1)));
            Assert.That(stage.Held, Is.Not.EqualTo(Things.None));
        }
    }
}
