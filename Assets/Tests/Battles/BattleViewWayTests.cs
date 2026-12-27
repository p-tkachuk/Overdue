using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How the view of a battle gets from one place to the next.</summary>
    public sealed class BattleViewWayTests
    {
        private const float NEARLY = 0.02f;

        [TestCase("1", 0.5f)]
        [TestCase("2.00", 0.15625f)]
        [TestCase("4", 0.04297f)]
        [TestCase("0.4", 1f)]
        [TestCase("0", 0.04297f)]
        public void ItGlidesAShareOfTheWayInEachFrame(string speed, float share)
        {
            // Its own yaw is 0, so its goal stays 240 along X and 112 up.
            BattleViewStage stage = new BattleViewStage("cammovemult", speed).Begin();
            Vector3 goal = new Vector3(240f, 0f, 112f), before = new Vector3(1000f, 0f, 0f);
            Vector3 first = stage.Frames(1).Eye.Place;
            Assert.That(Vector3.Distance(first, Vector3.Lerp(before, goal, share)), Is.LessThan(NEARLY));
            Vector3 second = stage.Frames(1, 0.1f).Eye.Place;
            Assert.That(Vector3.Distance(second, Vector3.Lerp(first, goal, share)), Is.LessThan(NEARLY));
        }

        // From 10 down to 25.017 down, and to a yaw of 180 from either side: that is 10 degrees and not 350. The view
        // of a scene can be tilted, and gets level as slowly.
        [TestCase(0.01f, 170f, 172f)]
        [TestCase(0.05f, -170f, -172f)]
        public void ItTurnsAFifthOfTheWayInEachFrame(float seconds, float from, float to)
        {
            BattleViewStage stage = new BattleViewStage()
                .Begin(new Eye(new Vector3(1000f, 0f, 0f), new Vector3(10f, from, 30f), 90f));
            Eye eye = stage.Frames(1, seconds).Eye;
            Assert.That(eye.Angles.X, Is.EqualTo(13.003f).Within(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Y, to), Is.LessThan(NEARLY));
            Assert.That(eye.Angles.Z, Is.EqualTo(24f).Within(NEARLY));
        }

        [TestCase("2", 0.05f, 3f)]
        [TestCase("4.00", 0.05f, 6f)]
        [TestCase("4", 0.025f, 3f)]
        public void ItGoesRoundByItsSpeedAndTheTime(string speed, float seconds, float yaw)
        {
            // It wants to be at 30. Frames of nearly no length let it glide to where the first has brought it.
            BattleViewStage stage = new BattleViewStage("cammovemult", speed, "camyaw", "30").Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.Frames(1, seconds).View.LetGo();
            stage.Frames(BattleViewStage.LONG, 1e-9f);
            Assert.That(stage.YawOfPlace(), Is.EqualTo(yaw).Within(NEARLY));
        }

        [Test]
        public void ItGoesTheShorterWayRound()
        {
            BattleViewStage stage = new BattleViewStage("camyaw", "0").Begin();
            stage.View.LookFrom(stage.Spot(2));
            stage.Frames(BattleViewStage.LONG).View.LookFrom(stage.Spot(3));
            stage.Frames(BattleViewStage.LONG).View.LookFrom(stage.Spot(4));
            stage.Frames(30);
            Assert.That(BattleViewStage.Apart(stage.YawOfPlace(), 225f), Is.LessThan(40f));
            stage.Frames(BattleViewStage.LONG);
            Assert.That(BattleViewStage.Apart(stage.YawOfPlace(), 270f), Is.LessThan(NEARLY));
        }

        [Test]
        public void WhileTheGameStandsStillSoDoesIt()
        {
            BattleViewStage stage = new BattleViewStage().Begin().Frames(3);
            Eye before = stage.Eye;
            stage.Frames(5, 0f);
            Assert.That((stage.Eye.Place, stage.Eye.Angles), Is.EqualTo((before.Place, before.Angles)));
        }

        [Test]
        public void ItsYawStaysForTheNextBattle()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(2));
            stage.Frames(BattleViewStage.LONG).View.End();
            stage.Begin().Frames(BattleViewStage.LONG);
            Assert.That(stage.YawOfPlace(), Is.EqualTo(105f).Within(NEARLY));
        }

        [Test]
        public void ItFollowsASceneOutOfSight()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.View.LookAt(stage.Spot(4));
            stage.Frames(BattleViewStage.LONG).ShowScene(new Vector3(0f, -30f, 500f));
            stage.Frames(1);
            stage.Views[Holder.Scene] = new Eye(new Vector3(-30f, 0f, 0f), Vector3.Zero, 90f);
            stage.Frames(1);

            // Its own yaw is at -90 now, whence it goes a 30th of the way to 180.
            Vector3 goal = stage.Battle.Layout.Arena.Place + new Vector3(Towards(-93f, 240f), 112f);
            Vector3 way = stage.Spot(4).Place - goal;
            Assert.That(BattleViewStage.Apart(stage.Eye.Angles.Y, BattleViewStage.YawOf(way)), Is.LessThan(NEARLY));
            stage.Frames(BattleViewStage.LONG);
            Assert.That(BattleViewStage.Apart(stage.YawOfPlace(), 180f), Is.LessThan(NEARLY), "without the 15 degrees");
            stage.Holds.LetGo(Holder.Scene, Things.View);
            stage.View.LetGo();
            stage.Frames(BattleViewStage.LONG);
            Assert.That(BattleViewStage.Apart(stage.YawOfPlace(), 180f), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItGlidesWhileASceneIsShownToo()
        {
            // The goal is 240 along X and 112 up, and only the angles are there at once.
            BattleViewStage stage = new BattleViewStage()
                .Begin(new Eye(new Vector3(1000f, 0f, 0f), new Vector3(10f, 90f, 30f), 90f));
            stage.ShowScene(new Vector3(300f, 0f, 0f));
            Eye eye = stage.Frames(1).Eye;
            Assert.That(Vector3.Distance(eye.Place, new Vector3(881.25f, 0f, 17.5f)), Is.LessThan(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Y, 180f), Is.LessThan(NEARLY));
            Assert.That(BattleViewStage.Apart(eye.Angles.Z, 0f), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItGlidesAfterAMiddleThatMoves()
        {
            BattleViewStage stage = new BattleViewStage().Begin().Frames(BattleViewStage.LONG);
            stage.View.Move(new Vector3(-320f, 0f, 0f));
            Assert.That(stage.Frames(1).Eye.Place.X, Is.EqualTo(190f).Within(NEARLY));
        }

        [Test]
        public void AMenuIsNoScene()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(2));
            stage.ShowScene(new Vector3(-100f, 0f, 0f));
            stage.Holds.LetGo(Holder.Scene, Things.View);
            stage.Holds.Take(Holder.Tool, Things.View);
            Assert.That(stage.Frames(BattleViewStage.LONG).YawOfPlace(), Is.EqualTo(105f).Within(NEARLY));
        }

        [Test]
        public void ItWritesOnlyBetweenItsBeginningAndItsEnd()
        {
            var stage = new BattleViewStage();
            stage.View.Frame(0.1f);
            stage.View.LetGo();
            stage.View.End();
            stage.Begin();
            Assert.That(stage.Eye.FieldOfView, Is.Zero);
            Vector3 last = stage.Frames(3).Eye.Place;
            stage.View.End();
            stage.View.LookFrom(stage.Spot(3));
            stage.View.Move(Vector3.One);
            Assert.That(stage.Frames(3).Eye.Place, Is.EqualTo(last));
        }

        private static Vector2 Towards(float yaw, float far) =>
            Vector2.Transform(new Vector2(far, 0f), Matrix3x2.CreateRotation(yaw * System.MathF.PI / 180f));
    }
}
