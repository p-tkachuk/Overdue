using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Where the view of a battle stands and where it looks, once it has got there.</summary>
    public sealed class BattleViewPlaceTests
    {
        private const float NEARLY = 0.05f;

        [Test]
        public void ItStandsInTheCylinder()
        {
            // 16 inside its side and 16 below half its height, 15 degrees beside the spot.
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(1));
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(new Vector2(eye.Place.X, eye.Place.Y).Length(), Is.EqualTo(240f).Within(NEARLY));
            Assert.That(eye.Place.Z, Is.EqualTo(112f).Within(NEARLY));
            Assert.That(stage.YawOfPlace(), Is.EqualTo(15f).Within(NEARLY));
        }

        [Test]
        public void TheArenaSizesIt()
        {
            var middle = new Vector3(1000f, -500f, 40f);
            BattleViewStage stage = new BattleViewStage(
                "volumeradius", "400", "volumeheight", "512", "camsidegap", "39.00", "camtopgap", "161.50",
                "camyaw", "90.00", "camidleoffset", "107.00").Begin(new Eye(middle, Vector3.Zero, 90f), middle);
            stage.View.LookFrom(stage.Spot(2));
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(Vector3.Distance(eye.Place, middle + new Vector3(-361f, 0f, 94.5f)), Is.LessThan(NEARLY));
            Assert.That(eye.Angles.X, Is.EqualTo(29.183f).Within(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Y, 0f), Is.LessThan(NEARLY));
        }

        // Its side is 256 from the middle, and half its height is 128.
        [Test]
        public void GapsCanBeWiderThanTheCylinder()
        {
            BattleViewStage stage = new BattleViewStage("camsidegap", "300", "camtopgap", "200", "camyaw", "0").Begin();
            stage.View.LookFrom(stage.Spot(1));
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(Vector3.Distance(eye.Place, new Vector3(-44f, 0f, -72f)), Is.LessThan(NEARLY));
        }

        [TestCase(-112f)]
        [TestCase(300f)]
        public void ASpotStraightBelowOrAboveCountsAsYaw0(float up)
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(2));
            stage.Frames(BattleViewStage.LONG);
            stage.Spot(2).Entity.MoveTo(new Vector3(0f, 0f, up), Vector3.Zero);
            Assert.That(stage.Frames(BattleViewStage.LONG).YawOfPlace(), Is.EqualTo(15f).Within(NEARLY));
        }

        [Test]
        public void ItLooksAtTheMiddleOrAtASpot()
        {
            BattleViewStage stage = new BattleViewStage("camyaw", "0").Begin();
            stage.View.LookFrom(stage.Spot(1));
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(eye.Angles.X, Is.EqualTo(25.017f).Within(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Y, 180f), Is.LessThan(NEARLY));
            stage.View.LookAt(stage.Spot(2));
            eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(eye.Angles.X, Is.EqualTo(28.985f).Within(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Y, 157.38f), Is.LessThan(NEARLY));
            Assert.That(eye.Angles.Z, Is.Zero);
            Assert.That(stage.YawOfPlace(), Is.EqualTo(0f).Within(NEARLY), "it still looks from the first");
        }

        [Test]
        public void LettingGoLeavesItAtItsSide()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(2));
            stage.View.LookAt(stage.Spot(4));
            stage.Frames(BattleViewStage.LONG).View.LetGo();
            stage.Spot(2).Entity.MoveTo(new Vector3(-100f, 0f, 0f), Vector3.Zero);
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(stage.YawOfPlace(), Is.EqualTo(105f).Within(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Y, -75f), Is.LessThan(NEARLY));
        }

        [Test]
        public void SpotsCanMove()
        {
            BattleViewStage stage = new BattleViewStage("camyaw", "0").Begin();
            stage.View.LookAt(stage.Spot(2));
            stage.View.LookFrom(stage.Spot(1));
            stage.Frames(BattleViewStage.LONG);
            stage.Spot(1).Entity.MoveTo(new Vector3(0f, -70f, 0f), Vector3.Zero);
            stage.Spot(2).Entity.MoveTo(new Vector3(0f, 0f, 112f), Vector3.Zero);
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(stage.YawOfPlace(), Is.EqualTo(-90f).Within(NEARLY));
            Assert.That(eye.Angles.X, Is.EqualTo(0f).Within(NEARLY));
        }

        [Test]
        public void TheMiddleCanMove()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.View.Move(new Vector3(-320f, 0f, 0f));
            stage.View.Move(new Vector3(0f, 0f, 10f));
            stage.Frames(BattleViewStage.LONG);
            Assert.That(stage.YawOfPlace(new Vector3(-320f, 0f, 0f)), Is.EqualTo(15f).Within(NEARLY));
            Assert.That(stage.Eye.Place.Z, Is.EqualTo(122f).Within(NEARLY));
            stage.View.End();
            stage.Begin().Frames(BattleViewStage.LONG);
            Assert.That(stage.Eye.Place.Z, Is.EqualTo(112f).Within(NEARLY), "the next battle has its own");
        }

        [Test]
        public void ASpotSaysHowItIsSeenWhoIsStruckThere()
        {
            BattleViewStage stage = new BattleViewStage("camtopgap", "50")
                .WithSpot(2, "camyaw", "40.00").WithSpot(3, "camtopgap", "0").Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.View.LookAt(stage.Spot(2));
            Assert.That(Settled(stage), Is.EqualTo((15, 78)));
            stage.View.LookAt(stage.Spot(2), true);
            Assert.That(Settled(stage), Is.EqualTo((40, 78)));
            stage.View.LookAt(stage.Spot(4));
            Assert.That(Settled(stage), Is.EqualTo((40, 78)));
            stage.View.LookAt(stage.Spot(3), true);
            Assert.That(Settled(stage), Is.EqualTo((15, 128)));
            stage.View.LookFrom(stage.Spot(2));
            Assert.That(Settled(stage), Is.EqualTo((105, 78)), "who is asked there is seen as all others");
        }

        [Test]
        public void AStruckSpotSaysAllButTheSizeAndLettingGoKeepsIt()
        {
            BattleViewStage stage = new BattleViewStage("camyaw", "0").WithSpot(
                2, "camsidegap", "56", "cammovemult", "4", "camidleoffset", "312", "volumeradius", "900").Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.Frames(BattleViewStage.LONG).View.LookAt(stage.Spot(2), true);
            Assert.That(stage.Frames(1).Eye.Place.X, Is.EqualTo(238.281f).Within(0.005f), "a share of 0.04297");
            stage.Frames(BattleViewStage.LONG).View.LetGo();
            Eye eye = stage.Frames(BattleViewStage.LONG).Eye;
            Assert.That(eye.Place.X, Is.EqualTo(200f).Within(NEARLY));
            Assert.That(eye.Angles.X, Is.EqualTo(64.722f).Within(NEARLY), "424 down on 200");
        }

        [Test]
        public void TheNextBattleBeginsAnew()
        {
            BattleViewStage stage = new BattleViewStage().WithSpot(2, "camtopgap", "50").Begin();
            stage.View.LookFrom(stage.Spot(2));
            stage.View.LookAt(stage.Spot(2), true);
            stage.Frames(BattleViewStage.LONG).View.End();
            stage.Spot(2).Entity.MoveTo(new Vector3(-100f, 0f, 0f), Vector3.Zero);
            Eye eye = stage.Begin().Frames(BattleViewStage.LONG).Eye;
            Assert.That(eye.Place.Z, Is.EqualTo(112f).Within(NEARLY), "by the words of the arena");
            Assert.That(stage.YawOfPlace(), Is.EqualTo(105f).Within(NEARLY), "from no spot");
            Assert.That(eye.Angles.X, Is.EqualTo(25.017f).Within(NEARLY), "at the middle");
        }

        [Test]
        public void TheLensSaysHowWideItIs()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.Narrow(60f);
            Assert.That(stage.Frames(1).Eye.FieldOfView, Is.EqualTo(60f));
        }

        private static (int Yaw, int Height) Settled(BattleViewStage stage)
        {
            stage.Frames(BattleViewStage.LONG);
            return ((int)MathF.Round(stage.YawOfPlace()), (int)MathF.Round(stage.Eye.Place.Z));
        }
    }
}
