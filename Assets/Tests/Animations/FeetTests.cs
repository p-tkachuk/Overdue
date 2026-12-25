using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What the sounds of steps ask for, and the screens that can be set moving.</summary>
    public sealed class FeetTests
    {
        private MadeUpStage stage;

        [SetUp]
        public void SetUp() => stage = new MadeUpStage();

        [TestCase(50f, 60f)]
        [TestCase(150f, 200f)]
        [TestCase(-50f, 60f)]
        public void StepsGoByTheWay(float speed, float turn)
        {
            Entity clerk = stage.Clerk();
            stage.Pass(0.2f);
            Assert.That(stage.Run.IsWalking(clerk, out float share), Is.False);
            Assert.That(share, Is.Zero);
            stage.Move(clerk, new Vector3(speed, 0f, 0f));
            int turns = 0;
            float before = -1f;
            stage.Pass(3.6f, () =>
            {
                bool isWalking = stage.Run.IsWalking(clerk, out float now);
                if (before >= 0f)
                {
                    Assert.That(isWalking, Is.True);
                    float gone = (now - before + 1f) % 1f;
                    Assert.That(gone, Is.EqualTo(System.Math.Abs(speed) / turn / 50f).Within(0.005f));
                    turns += now < before ? 1 : 0;
                }
                else if (isWalking)
                {
                    Assert.That(now, Is.LessThan(0.1f), "he begins with the beginning");
                }

                before = isWalking ? now : before;
            });
            Assert.That(turns, Is.EqualTo((int)(3.55f * System.Math.Abs(speed) / turn)).Within(1));
        }

        [Test]
        public void HisFeetKeepToTheStepsHoweverFastHeBegins()
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Member, runSpeed: 0f), ("amb_a", 5), ("walk_a", 20));
            stage.Pass(0.2f);

            // A frame at five times his gait, and then slowly on.
            one.StepTo(one.Place + new Vector3(6f, 0f, 0f), Vector3.Zero);
            stage.Frame(0.02f);
            for (int frame = 0; frame < 50; frame++)
            {
                one.StepTo(one.Place + new Vector3(0.2f, 0f, 0f), Vector3.Zero);
                stage.Frame(0.02f);
            }

            Assert.That(stage.Run.IsWalking(one, out float share), Is.True);
            Assert.That(stage.PlaceIn(one), Is.EqualTo(share * 20f).Within(3.01f));
        }

        [Test]
        public void OneWhoseModelCannotWalkHasStepsAllTheSame()
        {
            (Entity glider, _) = stage.With(MadeUpStage.Kind(Nature.Member), ("amb_a", 5));
            stage.Move(glider, new Vector3(50f, 0f, 0f));
            stage.Pass(1f);
            Assert.That(stage.Run.IsWalking(glider, out _), Is.True);
        }

        [Test]
        public void WhoPlaysWhatHeWasAskedForMakesNoSteps()
        {
            Entity clerk = stage.Clerk();
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            clerk.Animation.Ask(new Act("walk_a", ActKind.Loop));
            stage.Pass(0.5f, () => Assert.That(stage.Run.IsWalking(clerk, out _), Is.False));
        }

        [Test]
        public void WhoFliesThroughTheAirOrHasNoGaitMakesNone()
        {
            Entity thing = stage.Add(MadeUpStage.Kind(Nature.Puppet), MadeUpStage.CLERK);
            Entity slug = stage.Add(MadeUpStage.Kind(Nature.Character, 0f, 0f), MadeUpStage.CLERK);
            stage.Move(thing, new Vector3(50f, 0f, 0f));
            stage.Move(slug, new Vector3(50f, 0f, 0f));
            stage.Pass(0.5f);
            Assert.That(stage.Run.IsWalking(thing, out _), Is.False);
            Assert.That(stage.Run.IsWalking(slug, out _), Is.False);
        }

        [Test]
        public void ABillboardStandsStillUntilThePlayerChoosesOtherwise()
        {
            Entity screen = stage.Add(MadeUpStage.Kind(Nature.Puppet, description: "SodaBillboard"), MadeUpStage.CLERK);
            Entity crate = stage.Add(
                MadeUpStage.Kind(Nature.Puppet, description: "Billboard crate"), MadeUpStage.CLERK);
            int first = stage.ClerksModel["amb_a"].First;
            stage.Pass(0.5f, () => Assert.That(stage.ShowsJust(screen, first), Is.True));
            stage.Choices.HasMovingBillboards = true;
            stage.Pass(0.35f);
            Assert.That(stage.NameOf(screen), Is.EqualTo("amb_a"));
            Assert.That(stage.PlaceIn(screen), Is.EqualTo(3.5f).Within(1f));
            Assert.That(stage.ShowsJust(crate, first), Is.True);
            stage.Choices.HasMovingBillboards = false;
            stage.Pass(0.1f);
            float held = stage.PlaceIn(screen);
            stage.Pass(1f);
            Assert.That(stage.PlaceIn(screen), Is.EqualTo(held).Within(0.01f));
        }
    }
}
