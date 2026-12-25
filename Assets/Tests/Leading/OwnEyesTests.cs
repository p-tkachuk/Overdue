using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>When the player looks out of the leader's own eyes.</summary>
    public sealed class OwnEyesTests
    {
        [Test]
        public void HeBeginsLevelTheWayThePlayerLooked()
        {
            MadeUpView view = Looking();
            Assert.That(view.Run.IsFromHisEyes, Is.True);
            view.AssertPlace(new Vector3(0f, 0f, 72f));
            view.AssertAngles(0f, 30f);
            Assert.That(view.Leader.Angles.Y, Is.EqualTo(30f).Within(0.01f), "He turns to it.");
        }

        [Test]
        public void HisEyesAreAlways72UpAndTheViewGoesWithThemAtOnce()
        {
            MadeUpView view = Looking();
            view.Settings.Set("cam_lift", 20f);
            view.Leader.Kind = new EntityKind("character_pal", Nature.Character);
            view.Step(new Vector3(500f, 40f, 10f)).Frame();
            view.AssertPlace(new Vector3(500f, 40f, 82f));
        }

        [Test]
        public void ACeilingLowersThem()
        {
            var view = new MadeUpView(
                MadeUpSolids.Floor(0f),
                MadeUpSolids.Block(new Vector3(-300f, -300f, 60f), new Vector3(300f, 300f, 90f)));
            view.Step(new Vector3(0f, 0f, 0.1f)).Enter().Run.IsFromHisEyes = true;
            view.Frame();
            view.AssertPlace(new Vector3(0f, 0f, 56f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryMovementTurnsHimAtOnceWhoeverHasThePointer(bool isLed)
        {
            MadeUpView view = Looking();
            view.IsLed = isLed;
            view.Holds.Take(Holder.Talk, Things.Pointer);
            view.Move(-100f, 200f);
            view.AssertAngles(20f, 40f);
            Assert.That(view.Run.Yaw, Is.EqualTo(40f).Within(0.01f));
            Assert.That(view.Leader.Angles.X, Is.Zero);
            Assert.That(view.Leader.Angles.Y, Is.EqualTo(40f).Within(0.01f));
        }

        [TestCase(-2000f, 89f)]
        [TestCase(2000f, -89f)]
        public void HeLooksNearlyStraightUpAndDown(float up, float pitch)
        {
            MadeUpView view = Looking();
            for (int frame = 0; frame < 20; frame++)
            {
                view.Move(0f, -up / 20f);
            }

            view.AssertAngles(pitch, 30f);
        }

        // The arc goes from 40 on by 200 degrees, to 240.
        [TestCase(41f, 41f)]
        [TestCase(180f, 180f)]
        [TestCase(-125f, 235f)]
        [TestCase(30f, 40f)]
        [TestCase(-30f, 40f)]
        [TestCase(-50f, 240f)]
        [TestCase(-115f, 240f)]
        public void ALineKeepsHisYawInAnArc(float turned, float yaw)
        {
            MadeUpView view = Looking();
            view.Console.Run("firstperson_yawbounds 0 360");
            view.Move((30f - turned) * 10f, 0f);
            view.Console.Run("firstperson_yawbounds 40 200");
            view.Frame();
            view.AssertAngles(0f, yaw);
        }

        [TestCase(-30f, -30f)]
        [TestCase(20f, 0f)]
        [TestCase(-80f, -55f)]
        public void AndHisPitch(float turned, float pitch)
        {
            MadeUpView view = Looking();
            view.Console.Run("firstperson_pitchbounds -55 55");
            view.Move(0f, turned * 10f);
            view.AssertAngles(pitch, 30f);
        }

        [Test]
        public void TheLinesCountRightAfterItIsSet()
        {
            MadeUpView view = Looking();
            view.Run.IsFromHisEyes = false;
            view.Frame().Run.IsFromHisEyes = true;
            view.Console.Run("firstperson_yawbounds 40 200");
            view.Frame();
            view.AssertAngles(0f, 40f);
        }

        [Test]
        public void TheArcsAreForgottenOnceHeIsSeenFromBehind()
        {
            MadeUpView view = Looking();
            view.Console.Run("firstperson_yawbounds 40 200");
            view.Console.Run("firstperson_pitchbounds -55 55");
            view.Frame().Run.IsFromHisEyes = false;
            view.Console.Run("firstperson_yawbounds 100 10");
            view.Frame().Run.IsFromHisEyes = true;
            view.Move(700f, 300f);
            view.AssertAngles(30f, -30f);
        }

        [Test]
        public void HisOwnLookIsNotTouched()
        {
            MadeUpView view = Looking();
            Assert.That(view.Leader.Look.IsHidden, Is.False, "Whoever else looks at him sees him.");
            view.Leader.Look.IsHidden = true;
            view.Frame().Run.IsFromHisEyes = false;
            view.Frame();
            Assert.That(view.Leader.Look.IsHidden, Is.True, "A story has hidden him.");
        }

        [Test]
        public void HeIsNotDrawnMeanwhile()
        {
            MadeUpView view = Looking();
            Assert.That(view.Run.Unseen, Is.SameAs(view.Leader));
            view.Holds.Take(Holder.Scene, Things.Leader);
            view.Frame();
            Assert.That(view.Run.Unseen, Is.SameAs(view.Leader), "A scene that only has him looks out of his eyes too.");
            view.Level.Leader = view.AddSomebody(new Vector3(90f, 0f, 0f));
            view.Frame();
            Assert.That(view.Run.Unseen, Is.SameAs(view.Leader));
            view.Level.Leader = null;
            view.Frame();
            Assert.That(view.Run.Unseen, Is.Null);
            view.Level.Leader = view.AddSomebody(new Vector3(0f, 90f, 0f));
            view.Frame().Run.IsFromHisEyes = false;
            view.Frame();
            Assert.That(view.Run.Unseen, Is.Null);
        }

        [Test]
        public void TheVariablesStayAsTheyAreUntilHeIsSeenFromBehindAgain()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f));
            view.Frame().Run.IsFromHisEyes = true;
            view.Settings.Set("m_yaw", -0.02f);
            view.IsLed = true;
            view.Move(100f, 0f);
            Assert.That(view.Settings.Applied, Is.Empty);
            view.AssertAngles(0f, 4f);

            view.Run.IsFromHisEyes = false;
            Assert.That(view.Frame().Settings.Applied, Is.EqualTo(new[] { SettingsFor.Walking }));
        }

        [Test]
        public void AfterwardsTheViewGoesBackBehindHimAsAlways()
        {
            MadeUpView view = Looking();
            view.Move(0f, 850f);
            view.AssertAngles(85f, 30f);
            view.Run.IsFromHisEyes = false;
            view.Frame();
            Vector3 eyes = new Vector3(0f, 0f, 72f);
            Vector3 end = MadeUpView.Behind(Vector3.Zero, 70f, 30f);
            view.AssertPlace(eyes + (end - eyes) * 0.159f, 0.5f);
            view.AssertAngles(73f, 30f);
            view.Go(120);
            view.AssertPlace(end);
        }

        [Test]
        public void WhoHasTheViewOrHimIsNotDisturbed()
        {
            MadeUpView view = Looking();
            view.TakeView(Holder.Scene, Vector3.Zero, Vector3.Zero);
            view.Leader.Take(Driver.Scene);
            view.Leader.PutAt(new Vector3(70f, 0f, 0f), new Vector3(0f, 200f, 0f));
            view.Move(100f, 0f);
            Assert.That(view.Leader.Angles.Y, Is.EqualTo(200f));
            view.AssertPlace(new Vector3(70f, 0f, 72f));
            view.AssertAngles(0f, 200f);

            view.Holds.LetGo(Holder.Scene, Things.View);
            view.Move(100f, 0f);
            Assert.That(view.Leader.Angles.Y, Is.EqualTo(200f), "A scene still drives him.");
            Assert.That(MathF.IEEERemainder(view.Run.Yaw - 190f, 360f), Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void CenterDoesNothing()
        {
            MadeUpView view = Looking();
            view.Move(0f, 200f).Run.Center();
            view.Run.Zip();
            view.Frame();
            view.AssertAngles(20f, 30f);
            view.AssertPlace(new Vector3(0f, 0f, 72f));
        }

        // He faced 0 while the player looked 25 down and to 30.
        private static MadeUpView Looking()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { IsLed = true };
            view.Frame().Move(-300f, 100f);
            view.IsLed = false;
            view.Go(30).Run.IsFromHisEyes = true;
            return view.Frame();
        }
    }
}
