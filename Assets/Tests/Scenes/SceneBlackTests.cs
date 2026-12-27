using System.Numerics;
using NUnit.Framework;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>A level comes out of the black: it is the colour over the view that scripts change too.</summary>
    public sealed class SceneBlackTests
    {
        private const float FRAME = 0.05f;

        private static readonly Vector4 BLACK = Vector4.UnitW;

        private SceneStage stage;

        [SetUp]
        public void Begin()
        {
            stage = new SceneStage();
            stage.Enter();
        }

        private Vector4 After(int frames, float seconds = FRAME)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                stage.Frame(seconds);
            }

            return stage.Shown.Veil;
        }

        private static void IsNear(Vector4 actual, Vector4 expected) =>
            Assert.That(Vector4.Distance(actual, expected), Is.LessThan(0.11f), $"{actual} is not {expected}");

        [Test]
        public void ThreePicturesAreBlackAndThenItClearsInHalfASecond()
        {
            for (int picture = 0; picture < 3; picture++)
            {
                Assert.That(After(1, Clock.TICK), Is.EqualTo(BLACK));
            }

            IsNear(After(5), new Vector4(0f, 0f, 0f, 0.5f));
            Assert.That(After(6), Is.EqualTo(Vector4.Zero));
        }

        [Test]
        public void ItIsSoWithEveryLevel()
        {
            After(20);
            stage.Change();

            Assert.That(After(3), Is.EqualTo(BLACK));
            Assert.That(After(11), Is.EqualTo(Vector4.Zero));
        }

        [Test]
        public void ItStaysWhileTheTimeStandsStill()
        {
            Assert.That(After(20, 0f), Is.EqualTo(BLACK));
            IsNear(After(5), new Vector4(0f, 0f, 0f, 0.5f));
        }

        [Test]
        public void AnotherColourTakesItsPlace()
        {
            After(5);
            stage.Dialogs.Say("flashscreenf 0 0 0 0 0");

            Assert.That(After(1), Is.EqualTo(Vector4.Zero));
            Assert.That(After(1), Is.EqualTo(Vector4.Zero));
        }

        [Test]
        public void OneThatIsAskedForBeforeAnythingIsSeenWaitsForThreePictures()
        {
            stage.Dialogs.Say("flashscreenf 1 1 1 1 0");

            Assert.That(After(3), Is.EqualTo(BLACK));
            Assert.That(After(1), Is.EqualTo(Vector4.One));
        }

        [Test]
        public void OneThatTakesItsTimeGoesOnFromTheBlack()
        {
            stage.Dialogs.Say("flashscreenf 1 1 1 1 2");

            IsNear(After(3 + 20), new Vector4(0.5f, 0.5f, 0.5f, 1f));
            Assert.That(After(21), Is.EqualTo(Vector4.One));
        }
    }
}
