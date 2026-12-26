using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How the view goes to its place and turns, frame by frame, high above everybody.</summary>
    internal sealed class TalkViewWayTests
    {
        private const float HIGH = 500f;

        // It stops as near as that to its place.
        private const float CLOSE = 0.2f;

        // More than the view goes in a frame with the speed it begins with, which is 20.
        private const float FRAME = 20.1f;

        [TestCase(100f, 100f, 5f)]
        [TestCase(100f, 100000f, 50f)]
        [TestCase(11f, 100000f, 5.5f)]
        [TestCase(10f, 100000f, 50f)]
        [TestCase(2f, 100000f, 10f)]
        public void ItsSpeedHangsOnHowFarItIsAway(float lag, float speed, float expected)
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say("cam_from 1000 0 500", $"cam_set cam_lagfactor {lag}", $"cam_set cam_movespeed {speed}").Go();
            stage.AssertPlace(new Vector3(expected, 0f, HIGH), within: CLOSE);
        }

        [Test]
        public void ItSetsOutSlowlyForAPlaceNearby()
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say("cam_from 100 0 500").Go();
            stage.AssertPlace(new Vector3(4f, 0f, HIGH), within: CLOSE);
            stage.Go();
            stage.AssertPlace(new Vector3(10.4f, 0f, HIGH), within: CLOSE);
        }

        [Test]
        public void WhatIsNearbyHangsOnItsDistance()
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say("cam_set cam_fardist 40", "cam_from 100 0 500").Go();
            stage.AssertPlace(new Vector3(20f, 0f, HIGH), within: CLOSE);
        }

        [TestCase(100f, 9f, 4.5f)]
        [TestCase(11f, 0.99f, 0.495f)]
        [TestCase(10f, 90f, 45f)]
        [TestCase(5f, 45f, 22.5f)]
        [TestCase(2000f, 90f, 45f)]
        public void ItTurnsAShareOfTheWay(float lag, float yaw, float pitch)
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say($"cam_set cam_lagfactor {lag}", "cam_to 0 100 400").Go();
            Assert.That(stage.Eye.Angles.Y, Is.EqualTo(yaw).Within(0.05f), "The yaw.");
            Assert.That(stage.Eye.Angles.X, Is.EqualTo(pitch).Within(0.05f), "The pitch, which is above 0 for down.");
        }

        [Test]
        public void ItTurnsTheShorterWayRound()
        {
            TalkViewStage stage = At(0f, 0f);
            Say(stage, 170f).Go(TalkViewStage.LONG);
            stage.Say("cam_set cam_lagfactor 100");
            Say(stage, 190f).Go();
            Assert.That(MathF.IEEERemainder(stage.Eye.Angles.Y - 172f, 360f), Is.EqualTo(0f).Within(0.05f));
        }

        [Test]
        public void AtOnceItIsThereAndTurnsAfterwards()
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say("cam_from 1000 1000 500", "cam_to 0 1000 500", "cam_zip");
            stage.AssertPlace(new Vector3(1000f, 1000f, HIGH));
            Assert.That(stage.Eye.Angles.Y, Is.EqualTo(90.8f).Within(0.1f), "It looks as from the place before.");
            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(0f, 1000f, HIGH));
        }

        [Test]
        public void AtOnceToAPlaceNearbyItGoesAFifthOfTheWay()
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say("cam_from 100 0 500", "cam_zip");
            stage.AssertPlace(new Vector3(20f, 0f, HIGH), within: CLOSE);
        }

        [TestCase(1)]
        [TestCase(0)]
        public void AWindowCanHaveItAtOnce(int isAtOnce)
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Open(new WindowView { From = "1000 1000 500", IsAtOnce = isAtOnce });
            stage.AssertPlace(new Vector3(1000f, 1000f, HIGH));
        }

        [Test]
        public void TakingTheViewIsAStepWithTheNumbersItBeginsWith()
        {
            // That step has gone for the place behind him already, so the one to his side is nearby.
            var stage = new TalkViewStage();
            stage.Open("anna", "hero", new WindowView { Yaw = 90, IsAtOnce = 1 });
            var behind = new Vector3(-45.25f, 0f, 69.25f);
            stage.AssertPlace(Vector3.Lerp(behind, new Vector3(0f, -45.25f, 69.25f), 0.2f));
        }

        [Test]
        public void ItGoesRoundACorner()
        {
            TalkViewStage stage = AtTheWall();
            stage.AssertPlace(new Vector3(0f, 40f, HIGH));
            for (int frame = 0; frame < TalkViewStage.LONG; frame++)
            {
                Vector3 before = stage.Eye.Place;
                stage.Go();
                Assert.That(Vector3.Distance(before, stage.Eye.Place), Is.LessThan(FRAME), "It leaps.");
                Assert.That(stage.Eye.Place.X < 53f || stage.Eye.Place.Y > 247f, Is.True, "It goes through the wall.");
            }

            stage.AssertPlace(new Vector3(300f, 300f, HIGH));
        }

        [Test]
        public void ItForgetsACornerThatItNeedsNoMore()
        {
            TalkViewStage stage = AtTheWall();
            stage.Say("cam_from -300 0 500");
            for (int frame = 0; frame < TalkViewStage.LONG; frame++)
            {
                stage.Go();
                Assert.That(stage.Eye.Place.Y, Is.LessThan(100f), "It goes for the corner first.");
            }

            stage.AssertPlace(new Vector3(-300f, 0f, HIGH));
        }

        [Test]
        public void ItIsAtOnceWhereItSeesNoWay()
        {
            TalkViewStage stage = AtTheWall();
            stage.Say("cam_from 700 0 500").Go();
            stage.AssertPlace(new Vector3(700f, 0f, HIGH));
        }

        [Test]
        public void NothingMovesWhileTheTimeStandsStill()
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Say("cam_from 1000 1000 500");
            stage.IsStill = true;
            stage.Go(9).AssertPlace(new Vector3(0f, 0f, HIGH), within: CLOSE);
            Assert.That(stage.Eye.Angles.Y, Is.EqualTo(0f).Within(0.05f));
        }

        [Test]
        public void ItWaitsForASceneAndGoesOnFromItsOwnPlace()
        {
            TalkViewStage stage = At(0f, 0f);
            stage.Holds.Take(Holder.Scene, Things.Leader | Things.View);
            stage.IsHeroFree = true;
            stage.Hero.PutAt(new Vector3(300f, 0f, 0f), Vector3.Zero);
            stage.Say("cam_from 1000 0 500", "cam_zip").Go(9);
            stage.AssertPlace(new Vector3(0f, 0f, HIGH), within: CLOSE);
            stage.Go(6);
            stage.IsHeroFree = false;
            stage.Holds.LetGo(Holder.Scene, Things.Leader | Things.View);
            stage.Go().AssertPlace(new Vector3(20f, 0f, HIGH), within: CLOSE);
        }

        // It stands there, and looks along X.
        private static TalkViewStage At(float x, float y, params Solid[] solids)
        {
            var stage = new TalkViewStage(solids);
            return stage.Say(FormattableString.Invariant($"cam_from {x} {y} {HIGH}"), "cam_to 1000 0 500")
                .Go(TalkViewStage.LONG);
        }

        // It is on its way to a place round a corner of a wall, which it was sent to in two pieces.
        private static TalkViewStage AtTheWall() =>
            At(0f, 0f, MadeUpSolids.Block(new Vector3(60f, -900f, 0f), new Vector3(500f, 240f, 1000f)))
                .Say("cam_from 0 300 500").Go().Say("cam_from 300 300 500").Go();

        // Has it look along a yaw.
        private static TalkViewStage Say(TalkViewStage stage, float yaw)
        {
            Vector3 place = TalkViewStage.From(new Vector3(0f, 0f, HIGH), yaw, 0f, 1000f);
            return stage.Say(FormattableString.Invariant($"cam_to {place.X} {place.Y} {place.Z}"));
        }
    }
}
