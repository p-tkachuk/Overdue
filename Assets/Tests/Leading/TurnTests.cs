using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>
    /// How the mouse turns the view. Counted is where the look goes: <c>Yaw</c>, and the pitch once it is shown.
    /// </summary>
    public sealed class TurnTests
    {
        [Test]
        public void EveryMovementTurnsWhileHeIsLed()
        {
            MadeUpView view = Looking(isLed: true);
            view.Move(30f, -40f);
            Assert.That(view.Run.Yaw, Is.EqualTo(-3f).Within(0.01f), "To the right is a lower yaw.");
            view.Go(10);
            view.AssertAngles(11f, -3f);
        }

        [Test]
        public void HowFarIsTheVariables()
        {
            MadeUpView view = Looking(isLed: true);
            view.Settings.Set("sensitivity", 3f);
            view.Settings.Set("m_yaw", 0.1f);
            view.Settings.Set("m_pitch", -0.02f);
            view.Move(10f, 100f).Go(10);
            view.AssertAngles(9f, -3f);
        }

        [TestCase(500f, 70f)]
        [TestCase(-1500f, -70f)]
        public void ItLooksNoFartherDownOrUpThan70(float down, float pitch)
        {
            MadeUpView view = Looking(isLed: true);
            view.Move(0f, down).Move(0f, down);
            view.Go(10);
            view.AssertAngles(pitch, 0f);
            view.Move(0f, down > 0f ? -100f : 100f).Go(10);
            view.AssertAngles(pitch - (down > 0f ? 10f : -10f), 0f);
        }

        // Of 100 counts, which turn by 10 degrees. Full within 160 of a side, none from 288 on.
        [TestCase(0f, -100f, 10f)]
        [TestCase(160f, -100f, 10f)]
        [TestCase(224f, -100f, 5f)]
        [TestCase(256f, -100f, 2.5f)]
        [TestCase(288f, -100f, 0f)]
        [TestCase(320f, -100f, 0f)]
        [TestCase(320f, 100f, 0f)]
        [TestCase(351f, 100f, 0f)]
        [TestCase(415f, 100f, -5f)]
        [TestCase(479f, 100f, -10f)]
        [TestCase(639f, 100f, -10f)]
        [TestCase(700f, 100f, -10f)]
        [TestCase(-60f, -100f, 10f)]
        [TestCase(0f, 100f, 0f)]
        [TestCase(224f, 100f, 0f)]
        [TestCase(639f, -100f, 0f)]
        public void WhileHeStandsAMovementToTheNearSideTurns(float at, float right, float yaw)
        {
            MadeUpView view = Looking(isLed: false);
            view.Pointer.Place = new Vector2(at, 240f);
            Assert.That(view.Move(right, 0f).Run.Yaw, Is.EqualTo(yaw).Within(0.1f));
        }

        // Full within 120 of the top and the bottom, none from 216 on.
        [TestCase(100f, -100f, 5f)]
        [TestCase(168f, -100f, 10f)]
        [TestCase(240f, 100f, 15f)]
        [TestCase(311f, 100f, 20f)]
        [TestCase(400f, 100f, 25f)]
        [TestCase(400f, -100f, 15f)]
        public void AndSoUpAndDown(float at, float down, float pitch)
        {
            MadeUpView view = Looking(isLed: false);
            view.Pointer.Place = new Vector2(320f, at);
            view.Move(0f, down).Go(10);
            view.AssertAngles(pitch, 0f, 0.1f);
        }

        [Test]
        public void HowNearIsTheVariables()
        {
            MadeUpView view = Looking(isLed: false);
            view.Settings.Choose("cam_oh", 10f);
            view.Settings.Choose("cam_ih", 20f);
            view.Settings.Choose("cam_ov", 0f);
            view.Settings.Choose("cam_iv", 100f);
            view.Settings.Apply(Overdue.Settings.SettingsFor.Standing);
            view.Pointer.Place = new Vector2(48f, 120f);
            view.Move(-100f, -100f).Go(20);
            view.AssertAngles(10f, 5f, 0.1f);
        }

        // Of 100 counts again. 40 units are the whole picture: after 10 the turn is full within 279.75 of a side, and none
        // from 375.75 on.
        [TestCase(10f, 320f, 5.807f)]
        [TestCase(10f, 279f, 10f)]
        [TestCase(10f, 376f, 0f)]
        [TestCase(40f, 638f, 10f)]
        [TestCase(300f, 638f, 10f)]
        public void WhoeverIsStillMovedTurnsFromFurtherInside(float gone, float at, float yaw)
        {
            MadeUpView view = Looking(isLed: false);
            view.Pointer.Place = new Vector2(at, 240f);
            view.Step(new Vector3(0f, gone, 0f));
            Assert.That(view.Move(-100f, 0f).Run.Yaw, Is.EqualTo(yaw).Within(0.1f));
        }

        [Test]
        public void HowFarHeIsMovedCountsFromTickToTick()
        {
            // A tick comes with every fifth frame.
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { FramesPerSecond = 50 };
            view.Pointer.Place = new Vector2(320f, 240f);
            GoToTick(view);
            view.Step(new Vector3(0f, 6f, 0f)).Frame();
            view.Step(new Vector3(0f, 10f, 0f)).Frame();
            Assert.That(view.Move(-100f, 0f).Run.Yaw, Is.EqualTo(5.807f).Within(0.1f), "Both steps of this tick.");
            GoToTick(view);
            float before = view.Run.Yaw;
            Assert.That(view.Move(-100f, 0f).Run.Yaw, Is.EqualTo(before), "Nothing in the next one.");
        }

        [Test]
        public void AnotherLeaderHasNotMovedBecauseHeStandsElsewhere()
        {
            MadeUpView view = Looking(isLed: false);
            view.Level.Leader = view.AddSomebody(new Vector3(0f, 500f, 0f));
            Assert.That(view.Move(-100f, 0f).Run.Yaw, Is.Zero);
        }

        [Test]
        public void WhenSomebodyElseHasThePointerItTurnsOnlyWhileHeIsLed()
        {
            MadeUpView view = Looking(isLed: false);
            view.Holds.Take(Holder.Talk, Things.Pointer);
            view.Pointer.Place = Vector2.Zero;
            Assert.That(view.Move(-100f, 0f).Run.Yaw, Is.Zero);
            view.IsLed = true;
            Assert.That(view.Move(-100f, 0f).Run.Yaw, Is.EqualTo(10f).Within(0.01f));
        }

        [Test]
        public void HeIsNotTurned()
        {
            MadeUpView view = Looking(isLed: false);
            view.Pointer.Place = Vector2.Zero;
            view.Move(-100f, 0f);
            Assert.That(view.Leader.Angles, Is.EqualTo(Vector3.Zero));
        }

        private static void GoToTick(MadeUpView view)
        {
            for (long now = view.Level.Ticks; view.Level.Ticks == now;)
            {
                view.Frame();
            }
        }

        private static MadeUpView Looking(bool isLed)
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { IsLed = isLed };
            return view.Frame();
        }
    }
}
