using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>The angle of view.</summary>
    public sealed class LensTests
    {
        [Test]
        public void ALineChangesItAtOnceAndForAsLongAsTheLevelLasts()
        {
            MadeUpView view = InALevel();
            view.Console.Run("fov 60");
            view.Frame();
            Assert.That(view.Eye.FieldOfView, Is.EqualTo(60f));
            Assert.That(view.Lens.Angle, Is.EqualTo(60f));
            view.TakeView(Holder.Talk, Vector3.Zero, Vector3.Zero);
            view.Frame().Holds.LetGo(Holder.Talk, Things.View);
            view.Run.IsFromHisEyes = true;
            Assert.That(view.Frame().Eye.FieldOfView, Is.EqualTo(60f));
        }

        [Test]
        public void ALevelBeginsWith90()
        {
            MadeUpView first = InALevel();
            first.Lens.Set(40f, 5f);
            var view = LeaderUnderTest.Create(
                first.Clock, first.Holds, first.Views, first.Pointer, first.Settings, new LineCommands());
            view.Lens.Set(50f);
            view.Enter(first.Level);
            Assert.That(view.Lens.Angle, Is.EqualTo(90f));
            Assert.That(first.Eye.FieldOfView, Is.EqualTo(90f));
        }

        [TestCase("fov 10 200", 6, 50f)]
        [TestCase("fov 10 200", 3, 70f)]
        [TestCase("fov 10 200", 12, 10f)]
        [TestCase("fov 10 200", 30, 10f)]
        [TestCase("fov 150 1000 sinusoidal", 15, 98.8f)]
        [TestCase("fov 150 1000 Sinusoidal", 30, 120f)]
        [TestCase("fov 150 1000 sinusoidal", 45, 141.2f)]
        [TestCase("fov 150 1000 linear", 15, 105f)]
        [TestCase("fov 150 1000 other", 15, 105f)]
        public void OrOverSoManyMilliseconds(string line, int frames, float angle)
        {
            MadeUpView view = InALevel();
            view.Console.Run(line);
            Assert.That(view.Go(frames).Eye.FieldOfView, Is.EqualTo(angle).Within(0.3f));
        }

        [Test]
        public void AnotherLineGoesOnFromWhereItIs()
        {
            MadeUpView view = InALevel();
            view.Console.Run("fov 10 200");
            view.Go(6).Console.Run("fov 90 1000");
            Assert.That(view.Go(30).Eye.FieldOfView, Is.EqualTo(70f).Within(0.3f));
        }

        [TestCase("fov")]
        [TestCase("fov 0")]
        [TestCase("fov -20")]
        [TestCase("fov 200")]
        public void OtherLinesChangeNothing(string line)
        {
            MadeUpView view = InALevel();
            view.Lens.Set(70f);
            view.Console.Run(line);
            Assert.That(view.Frame().Eye.FieldOfView, Is.EqualTo(70f));
        }

        [Test]
        public void ItGoesOnWhileAnotherHasTheViewAndStandsWithTheTime()
        {
            MadeUpView view = InALevel();
            view.TakeView(Holder.Talk, Vector3.Zero, Vector3.Zero);
            view.Lens.Set(50f, 1f, isSmooth: true);
            view.Go(30);
            Assert.That(view.Lens.Angle, Is.EqualTo(70f).Within(0.3f));
            view.IsStill = true;
            Assert.That(view.Go(30).Lens.Angle, Is.EqualTo(70f).Within(0.3f));
            view.IsStill = false;
            Assert.That(view.Go(30).Lens.Angle, Is.EqualTo(50f).Within(0.3f));
        }

        private static MadeUpView InALevel() => new MadeUpView(MadeUpSolids.Floor(0f)).Frame();
    }
}
