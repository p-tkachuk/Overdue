using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>When somebody else has the view, and how it comes back.</summary>
    public sealed class HolderTests
    {
        private static readonly Vector3 THERE = new Vector3(300f, -200f, 100f);

        [TestCase(Holder.Talk)]
        [TestCase(Holder.Battle)]
        [TestCase(Holder.Scene)]
        [TestCase(Holder.Tool)]
        public void MeanwhileItIsBehindHimAtOnce(Holder holder)
        {
            MadeUpView view = Turned();
            view.TakeView(holder, THERE, Vector3.Zero);
            for (int step = 1; step < 5; step++)
            {
                view.Leader.PutAt(new Vector3(100f * step, 0f, 0f), new Vector3(0f, 50f * step, 0f));
                view.Move(300f, 300f);
                view.AssertPlace(MadeUpView.Behind(view.Leader.Place, 25f, 50f * step));
                view.AssertAngles(25f, 50f * step);
                Assert.That(MathF.IEEERemainder(view.Run.Yaw - 50f * step, 360f), Is.EqualTo(0f).Within(0.01f));
            }

            Assert.That(view.Views[holder].Place, Is.EqualTo(THERE), "The other's is not touched.");
        }

        [Test]
        public void AlsoWhileASceneHasHimAndNobodyHasTheView()
        {
            MadeUpView view = Turned();
            view.Holds.Take(Holder.Scene, Things.Leader);
            view.Leader.PutAt(THERE, new Vector3(0f, 200f, 0f));
            view.Move(300f, 0f);
            view.AssertPlace(MadeUpView.Behind(THERE, 25f, 200f));
            view.AssertAngles(25f, 200f);

            view.Holds.LetGo(Holder.Scene, Things.Leader);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(THERE, 25f, 200f));
        }

        // By ticks, from 90 to 170 and on past 180.
        [TestCase(false)]
        [TestCase(true)]
        public void ItTurnsEvenlyWithOneWhomASceneTurns(bool isFromHisEyes)
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { FramesPerSecond = 40 };
            view.Enter().Run.IsFromHisEyes = isFromHisEyes;
            view.Holds.Take(Holder.Scene, Things.Leader);
            view.Leader.PutAt(Vector3.Zero, new Vector3(0f, 90f, 0f));
            view.Go(20);
            float faces = 90f;
            float shown = view.Eye.Angles.Y;
            for (int frame = 0; frame < 40; frame++)
            {
                if (view.Frame().Clock.IsTick)
                {
                    // He moves between this frame and the next, which is all the same to the view.
                    faces += 20f;
                    view.Leader.MoveTo(view.Leader.Place, new Vector3(0f, MathF.IEEERemainder(faces, 360f), 0f));
                }

                float turned = MathF.IEEERemainder(view.Eye.Angles.Y - shown, 360f);
                shown = view.Eye.Angles.Y;
                if (frame >= 8)
                {
                    Assert.That(turned, Is.EqualTo(5f).Within(0.1f), $"Frame {frame}.");
                }
            }
        }

        [TestCase(Holder.Talk, 0f)]
        [TestCase(Holder.Battle, 40f)]
        public void AfterATalkOrABattleItGoesOnFromWhereTheyLooked(Holder holder, float pitch)
        {
            MadeUpView view = Turned();
            view.TakeView(holder, THERE, new Vector3(40f, 150f, 0f));
            view.Leader.PutAt(Vector3.Zero, new Vector3(0f, 100f, 0f));
            view.Go(3);
            view.Holds.LetGo(holder, Things.View);
            view.Frame();
            Vector3 end = MadeUpView.Behind(Vector3.Zero, pitch, 100f);
            view.AssertPlace(THERE + (end - THERE) * 0.159f, 1f);
            view.AssertAngles(40f + (pitch - 40f) * 0.8f, 110f);

            view.Go(120);
            view.AssertPlace(end);
            view.AssertAngles(pitch, 100f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ATalkThatEndsWhileNothingHappensCountsOnceItGoesOn(bool isStill)
        {
            MadeUpView view = Turned();
            view.TakeView(Holder.Talk, THERE, new Vector3(40f, 150f, 0f));
            view.Leader.PutAt(Vector3.Zero, new Vector3(0f, 100f, 0f));
            view.Go(3);
            Entity leader = view.Leader;
            view.IsStill = isStill;
            view.Level.Leader = isStill ? leader : null;
            view.Holds.LetGo(Holder.Talk, Things.View);
            view.Go(3);
            view.IsStill = false;
            view.Level.Leader = leader;
            view.Frame();
            Vector3 end = MadeUpView.Behind(Vector3.Zero, 0f, 100f);
            view.AssertPlace(THERE + (end - THERE) * 0.159f, 1f);
            view.AssertAngles(8f, 110f);
        }

        [Test]
        public void AfterABattleItKeepsWithin70()
        {
            MadeUpView view = Turned();
            view.TakeView(Holder.Battle, THERE, new Vector3(85f, 0f, 0f));
            view.Frame().Holds.LetGo(Holder.Battle, Things.View);
            view.Go(20);
            view.AssertAngles(70f, 0f);
        }

        [TestCase(Holder.Scene)]
        [TestCase(Holder.Tool)]
        public void AfterASceneItIsThereAtOnce(Holder holder)
        {
            MadeUpView view = Turned();
            view.TakeView(holder, THERE, new Vector3(40f, 150f, 0f));
            view.Leader.PutAt(new Vector3(900f, 0f, 0f), new Vector3(0f, 100f, 0f));
            view.Frame().Holds.LetGo(holder, Things.View);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(view.Leader.Place, 25f, 100f));
            view.AssertAngles(25f, 100f);
        }

        [Test]
        public void ASceneCanAskWhereItWillComeBackTo()
        {
            MadeUpView view = Turned();
            view.TakeView(Holder.Scene, THERE, Vector3.Zero);
            view.Frame();
            view.Leader.PutAt(new Vector3(900f, 0f, 0f), new Vector3(0f, 100f, 0f));
            view.Run.Center();
            view.Run.Zip();
            Vector3 end = MadeUpView.Behind(view.Leader.Place, 0f, 100f);
            view.AssertPlace(end);
            view.AssertAngles(0f, 100f);

            view.Go(2).Holds.LetGo(Holder.Scene, Things.View);
            view.Frame();
            view.AssertPlace(end);
            view.AssertAngles(0f, 100f);
        }

        [Test]
        public void CenterTurnsTheLookBehindHimAndLevel()
        {
            MadeUpView view = Turned();
            view.Leader.PutAt(Vector3.Zero, new Vector3(0f, -90f, 0f));
            view.Run.Center();
            Assert.That(view.Run.Yaw, Is.EqualTo(-90f).Within(0.01f));
            view.Frame();
            view.AssertAngles(5f, -90f + 120f * 0.2f);
            view.Go(120);
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 0f, -90f));
        }

        [Test]
        public void ZipTakesItThereAtOnce()
        {
            MadeUpView view = Turned();
            view.Leader.PutAt(new Vector3(900f, 0f, 0f), Vector3.Zero);
            view.Run.Zip();
            view.AssertPlace(MadeUpView.Behind(view.Leader.Place, 25f, 30f));
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(view.Leader.Place, 25f, 30f));
        }

        [Test]
        public void ZipAfterATalkLeavesNothingOfItsView()
        {
            MadeUpView view = Turned();
            view.TakeView(Holder.Talk, THERE, new Vector3(40f, 150f, 0f));
            view.Frame().Holds.LetGo(Holder.Talk, Things.View);
            view.Run.Zip();
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 0f, 0f));
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 0f, 0f));
            view.AssertAngles(0f, 0f);
        }

        [Test]
        public void WhileTheTimeStandsStillNothingChanges()
        {
            MadeUpView view = Turned();
            view.IsStill = view.IsLed = true;
            view.Step(THERE);
            Vector3 place = view.Eye.Place;
            view.Move(300f, 0f);
            view.AssertPlace(place, 0.001f);
            view.AssertAngles(25f, 30f);
            Assert.That(view.Settings.Applied, Is.Empty);
        }

        [Test]
        public void AnotherLeaderIsFollowedFromWhereTheViewWas()
        {
            MadeUpView view = Turned();
            Vector3 before = view.Eye.Place;
            view.Level.Leader = view.AddSomebody(new Vector3(0f, 100f, 0f));
            view.Frame();
            view.AssertPlace(before + new Vector3(0f, 15.9f, 0f), 0.5f);
            view.AssertAngles(25f, 30f);
            Assert.That(view.Settings.Applied, Is.EqualTo(new[] { SettingsFor.Standing }));
        }

        [Test]
        public void SettingsArePutToUseWhenHeStartsAndWhenHeStops()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f));
            Assert.That(view.Enter().Settings.Applied, Is.EqualTo(new[] { SettingsFor.Standing }));
            Assert.That(view.Go(2).Settings.Applied, Is.Empty);
            view.IsLed = true;
            Assert.That(view.Frame().Settings.Applied, Is.EqualTo(new[] { SettingsFor.Walking }));
            Assert.That(view.Frame().Settings.Applied, Is.Empty);
            view.IsLed = false;
            Assert.That(view.Frame().Settings.Applied, Is.EqualTo(new[] { SettingsFor.Standing }));

            view.Leader.Kind = new EntityKind("somebody", Nature.Character);
            Assert.That(view.Frame().Settings.Applied, Is.EqualTo(new[] { SettingsFor.Standing }));

            view.TakeView(Holder.Talk, THERE, Vector3.Zero);
            Assert.That(view.Frame().Settings.Applied, Is.Empty);
            view.IsLed = true;
            Assert.That(view.Frame().Settings.Applied, Is.Empty, "The talk still has the view.");
            view.IsLed = false;
            view.Run.Zip();
            Assert.That(view.Settings.Applied, Is.Empty);
            view.Holds.LetGo(Holder.Talk, Things.View);
            Assert.That(view.Frame().Settings.Applied, Is.EqualTo(new[] { SettingsFor.Standing }));
        }

        // He looks 25 down and to 30 while he still faces 0.
        private static MadeUpView Turned()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { IsLed = true };
            view.Frame().Move(-300f, 100f);
            view.IsLed = false;
            view.Go(120);
            view.AssertAngles(25f, 30f);
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 25f, 30f));
            return view;
        }
    }
}
