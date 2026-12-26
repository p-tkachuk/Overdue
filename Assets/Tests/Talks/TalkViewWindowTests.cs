using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a window asks for.</summary>
    internal sealed class TalkViewWindowTests
    {
        // Where the way begins that the view stands off, for the leader.
        private static readonly Vector3 heroMiddle = new Vector3(0f, 0f, 24f);

        [Test]
        public void ItTakesTheViewAndLooksPastTheListenerAtTheSpeaker()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero");
            Assert.That(stage.HasTheView, Is.True);
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 64f));
            stage.AssertLooksAt(new Vector3(400f, 0f, 72f));
            Assert.That(stage.Eye.FieldOfView, Is.EqualTo(90f));
        }

        [Test]
        public void AWindowGivesTheNumbers()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero", new WindowView { Yaw = 90, Pitch = -20, Distance = 100, Lift = 24 });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 270f, -20f, 100f));
            stage.AssertLooksAt(new Vector3(400f, 0f, 24f));
        }

        [Test]
        public void WhatAWindowLeavesOutComesFromItsKind()
        {
            var stage = new TalkViewStage
            {
                Kinds = "far from(9 9 9) far(300)\r\nNear yaw(90) pitch(-20) far(30) near(5) lift(24) occlude(1)\r\n",
            };
            stage.Open("anna", "hero", new WindowView { Kind = "neaR", Distance = 100 });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 270f, -20f, 100f));
            stage.AssertLooksAt(new Vector3(400f, 0f, 24f));
        }

        [Test]
        public void AKindSaysWhatIsInTheWayAndTheWindowGoesBeforeIt()
        {
            // Somebody stands where the view would be, and is 12 units wide to each side.
            var stage = new TalkViewStage { Kinds = "wide yaw(45) pitch(-20) far(100) occlude(0)" };
            stage.Add("other", new Vector3(-4f, -94f, 20f));
            stage.Open("anna", "hero", new WindowView { Kind = "wide", Yaw = 90 });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 285f, -20f, 100f));
        }

        [Test]
        public void AKindSaysHowFastItGoes()
        {
            var stage = new TalkViewStage { Kinds = "slow from(1000 0 500) to(0 1000 500) speed(100) lag(100)" };
            stage.Say("cam_from 0 0 500", "cam_to 1000 0 500").Go(TalkViewStage.LONG);
            stage.Open(new WindowView { Kind = "slow" });
            stage.Go().AssertPlace(new Vector3(5f, 0f, 500f));
            Assert.That(stage.Eye.Angles.Y, Is.EqualTo(9f).Within(0.1f), "A tenth of the way.");
        }

        [Test]
        public void AKindCanHaveItsEndsAndItsAngle()
        {
            var stage = new TalkViewStage { Kinds = "shot from(100 200 300) to(-50 -60 70) fov(60)" };
            stage.Open("anna", "hero", new WindowView { Kind = "shot" });
            stage.Go(TalkViewStage.LONG).AssertPlace(new Vector3(100f, 200f, 300f));
            stage.AssertLooksAt(new Vector3(-50f, -60f, 70f));
            Assert.That(stage.Lens.Asked, Is.EqualTo(new[] { "60 in 1" }));
        }

        [Test]
        public void WithoutTheFileAWindowHasItsOwnNumbers()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero", new WindowView { Kind = "near", Distance = 100 });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 100f));
        }

        [Test]
        public void TheEndsOfAWindowGoBeforeThoseOfItsTalk()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero", new WindowView { From = "10 20 30", To = "40 50 60" });
            stage.Go(TalkViewStage.LONG).AssertPlace(new Vector3(10f, 20f, 30f));
            stage.AssertLooksAt(new Vector3(40f, 50f, 60f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheChosenOneStandsForAClickAndForAWindowWithoutATalk(bool isTalk)
        {
            var stage = new TalkViewStage();
            stage.Choice.PointedAt = stage.Add(string.Empty, new Vector3(0f, 300f, 0f), "sequence", "12:7");
            if (isTalk)
            {
                stage.Open("_CLICK_", "hero");
            }
            else
            {
                stage.Open(new WindowView());
            }

            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(0f, 300f, 72f));
        }

        [Test]
        public void TheChosenOneIsNamedByHisTargetname()
        {
            var stage = new TalkViewStage();
            stage.Hero.SetWord("sequence", "12:7");
            stage.Anna.SetWord("sequence", "12:7");
            stage.Open("_click_", "hero");
            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(400f, 0f, 72f));
        }

        [Test]
        public void WhenNobodyIsChosenATalkFillsNothingIn()
        {
            var stage = new TalkViewStage { Kinds = "ahead fwd(50)" };
            stage.Choice.PointedAt = null;
            stage.Open("anna", "anna", new WindowView { Kind = "ahead" });
            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(50f, 0f, 72f));
        }

        [Test]
        public void TheNextWindowKeepsWhatItDoesNotGive()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero", new WindowView { Yaw = 90, Pitch = -20, Distance = 100, From = "hero" });
            stage.Go().Open(new WindowView { Pitch = -30 });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 270f, -30f, 100f));
        }

        [Test]
        public void EachTimeItTakesTheViewItBeginsAnew()
        {
            var stage = new TalkViewStage();
            stage.Open(new WindowView
            {
                Yaw = 90, Pitch = -20, Distance = 100, From = "hero", To = "anna", Restores = 1,
            });
            stage.View.LookBack();
            stage.Open(new WindowView { From = "hero", To = "anna" });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 64f));
        }

        [Test]
        public void ANameThatIsNotThereLeavesTheEndAsItWas()
        {
            var stage = new TalkViewStage();
            stage.Open(new WindowView { From = "10 20 30", To = "anna" });
            stage.Open(new WindowView { From = "nobody", To = "nobody" });
            stage.Go(TalkViewStage.LONG).AssertPlace(new Vector3(10f, 20f, 30f));
            stage.AssertLooksAt(new Vector3(400f, 0f, 72f));
        }

        [TestCase(null, "50 in 1")]
        [TestCase(1, "50 in 0")]
        public void ItsAngleComesInASecondOrAtOnce(int? isAtOnce, string expected)
        {
            var stage = new TalkViewStage();
            stage.Open(new WindowView { From = "anna", IsAtOnce = isAtOnce });
            stage.Open(new WindowView { Angle = 50, IsAtOnce = isAtOnce });
            Assert.That(stage.Lens.Asked, Is.EqualTo(new[] { expected }));
        }

        [Test]
        public void WhileAScenePlaysAWindowOnlyHasItsAngle()
        {
            var stage = new TalkViewStage();
            stage.Holds.Take(Holder.Scene, Things.Leader | Things.View);
            stage.Open("anna", "hero", new WindowView { Angle = 50 });
            stage.Holds.LetGo(Holder.Scene, Things.Leader | Things.View);
            Assert.That(stage.HasTheView, Is.False);
            Assert.That(stage.Lens.Asked, Has.Count.EqualTo(1));
        }

        [Test]
        public void ItBeginsWhereTheWalkingViewIsAndTurnsTheLeaderThatWay()
        {
            var stage = new TalkViewStage();
            stage.Views[Holder.Walking] = new Eye(new Vector3(1000f, 0f, 0f), new Vector3(10f, 20f, 0f), 90f);
            stage.Walking.Yaw = 33f;
            stage.Go();
            stage.Open(new WindowView { From = "0 0 0", To = "anna" });
            Assert.That(stage.Hero.Angles, Is.EqualTo(new Vector3(0f, 33f, 0f)));
            stage.Go().AssertPlace(new Vector3(1000f, 0f, 0f), within: 45f);
        }

        [Test]
        public void OneWhoLookedOutOfHisOwnEyesDoesNoMore()
        {
            var stage = new TalkViewStage();
            stage.Walking.IsFromHisEyes = true;
            stage.Open("anna", "hero");
            Assert.That(stage.Walking.IsFromHisEyes, Is.False);
        }

        [Test]
        public void BetweenTwoLevelsNothingHappens()
        {
            var stage = new TalkViewStage();
            stage.View.Leave();
            stage.Open("anna", "hero", new WindowView { Angle = 50 });
            stage.View.LookBack();
            stage.Say(
                "cam_anoxmariomode 1", "cam_from 1 2 3", "cam_to anna", "cam_zip", "cam_set cam_yaw 3", "cam_restore")
                .SayToConsole("caminit", "camkill");
            Assert.That(stage.HasTheView, Is.False);
        }
    }
}
