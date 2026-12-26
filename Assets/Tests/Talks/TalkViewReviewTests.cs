using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What is easily read over in how the view of a talk goes.</summary>
    internal sealed class TalkViewReviewTests
    {
        private static readonly Vector3 heroMiddle = new Vector3(0f, 0f, 24f);

        [Test]
        public void AFallCountsAsAWalk()
        {
            TalkViewStage stage = Free();
            stage.Hero.StepTo(new Vector3(0f, 0f, -5f), Vector3.Zero);
            Assert.That(stage.Go().HasTheView, Is.False);
        }

        [Test]
        public void AnotherLeaderCountsFromWhereHeStands()
        {
            TalkViewStage stage = Free();
            stage.GoToTick();
            stage.Level.Leader = stage.Anna;
            Assert.That(stage.Go(2).HasTheView, Is.True, "He leads from 400 units away, and has not walked.");
            stage.Anna.StepTo(stage.Anna.Place + new Vector3(3f, 0f, 0f), Vector3.Zero);
            Assert.That(stage.Go().HasTheView, Is.False);
        }

        [Test]
        public void WhereHeWasIsKnownWithoutTheView()
        {
            var stage = new TalkViewStage { IsHeroFree = true };
            stage.Hero.StepTo(new Vector3(100f, 0f, 0f), Vector3.Zero);
            stage.Go(9);
            stage.Say("cam_from anna");
            Assert.That(stage.HasTheView, Is.True, "He has stood still for a tick.");
        }

        [Test]
        public void TheForerunnerStaysWhereItWasWhileTheViewIsGivenBack()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from 0 0 500").Go(TalkViewStage.LONG);
            stage.Say("cam_from null").Go(9);
            stage.Views[Holder.Walking] = new Eye(new Vector3(0f, 0f, 500f), Vector3.Zero, 90f);
            stage.Say("cam_from 100 0 500");
            stage.AssertPlace(new Vector3(4f, 0f, 500f));
        }

        [Test]
        public void AStepEndsAtTheSecondCorner()
        {
            // Round three sides of a block, with a step that is long enough for all of the way.
            var stage = new TalkViewStage(
                MadeUpSolids.Block(new Vector3(60f, -900f, 0f), new Vector3(500f, 240f, 1000f)));
            stage.Say("cam_from 0 0 500", "cam_to anna").Go(TalkViewStage.LONG);
            stage.Say("cam_set cam_movespeed 0", "cam_from 0 300 500").Go();
            stage.Say("cam_from 600 300 500").Go();
            stage.Say("cam_from 600 0 500").Go();
            stage.AssertPlace(new Vector3(0f, 0f, 500f));
            stage.Say("cam_set cam_movespeed 100000", "cam_set cam_lagfactor 100000").Go();
            stage.AssertPlace(new Vector3(600f, 300f, 500f));
            stage.Go().AssertPlace(new Vector3(600f, 0f, 500f));
        }

        [Test]
        public void ItStandsBehindTheLeaderAsHeIsDrawnTurning()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_anoxmariomode 1", "cam_set cam_lagfactor 2000", "cam_set cam_movespeed 100000");
            stage.Go(TalkViewStage.LONG).GoToTick();
            Vector3 before = stage.Eye.Place;
            stage.Hero.MoveTo(Vector3.Zero, new Vector3(0f, 90f, 0f));
            stage.Go();
            Vector3 behind = TalkViewStage.From(heroMiddle, 180f + 90f * stage.Clock.Share, -45f, 64f);
            stage.AssertPlace(Vector3.Lerp(before, behind, 0.2f), within: 0.5f);
        }

        [Test]
        public void ItStandsFurtherRoundTheLeaderToo()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_anoxmariomode 1", "cam_set cam_yaw 90").Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, 270f, -45f, 64f));
        }

        [Test]
        public void AnEmptyPlaceInThePartyIsNobody()
        {
            var stage = new TalkViewStage();
            stage.Add("playerchar2", new Vector3(0f, 300f, 0f));
            stage.Say("cam_from PlayerChar2");
            Assert.That(stage.HasTheView, Is.False);
        }

        [Test]
        public void ANameWithoutANumberSetsNothing()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_to anna", "cam_set cam_yaw 40", "cam_set cam_yaw").Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, 220f, -45f, 64f));
        }

        [TestCase("cam_from_edictnumber")]
        [TestCase("cam_from_edictnumber null")]
        [TestCase("cam_from")]
        public void ALineThatNamesNobodyTakesTheEndAway(string line)
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from anna", line);
            Assert.That(stage.HasTheView, Is.False);
        }

        [TestCase(1, 20f)]
        [TestCase(0, 300f)]
        public void PeopleAreInTheWayOfAGlideToo(int keepsClear, float expected)
        {
            // Without a way it is there at once.
            var stage = new TalkViewStage();
            stage.Add("ben", new Vector3(150f, 0f, 470f));
            stage.Open(new WindowView { From = "0 0 500", To = "anna", KeepsClear = keepsClear });
            stage.Go(TalkViewStage.LONG).Say("cam_from 300 0 500").Go();
            stage.AssertPlace(new Vector3(expected, 0f, 500f));
        }

        [Test]
        public void ItsAngleOfViewIsThatOfTheLens()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from anna");
            stage.Lens.Set(50f, 0f, isSmooth: false);
            Assert.That(stage.Go().Eye.FieldOfView, Is.EqualTo(50f));
        }

        // The view is the talk's, but nothing keeps it or the leader.
        private static TalkViewStage Free()
        {
            var stage = new TalkViewStage { IsHeroFree = true };
            return stage.Say("cam_from 0 0 500", "cam_to anna").Go(9);
        }
    }
}
