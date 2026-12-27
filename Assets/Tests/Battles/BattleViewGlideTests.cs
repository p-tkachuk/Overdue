using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How the view of a battle awaits a scene that glides back to it.</summary>
    public sealed class BattleViewGlideTests
    {
        private const float NEARLY = 0.05f;

        // The side of a scene that is seen from there, 240 from the middle and 112 up.
        private static readonly Vector3 AT_270 = new Vector3(0f, -240f, 112f);

        [Test]
        public void ItIsAtOnceWhereItIsToBe()
        {
            BattleViewStage stage = AfterGlideBegan();
            Assert.That(Apart(stage, AT_270), Is.LessThan(NEARLY));
            Assert.That(stage.Eye.Angles.X, Is.EqualTo(25.017f).Within(NEARLY), "at the middle, and at no spot");
            Assert.That(BattleViewStage.Apart(stage.Eye.Angles.Y, 90f), Is.LessThan(NEARLY));
            Assert.That(BattleViewStage.Apart(stage.Eye.Angles.Z, 0f), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItStandsStillWhileTheSceneGlides()
        {
            BattleViewStage stage = AfterGlideBegan();
            stage.ShowScene(new Vector3(-30f, 0f, 0f));
            stage.View.LookFrom(stage.Spot(1));
            stage.View.LookAt(stage.Spot(2));
            Assert.That(Apart(stage.Frames(30), AT_270), Is.LessThan(NEARLY));
            Assert.That(BattleViewStage.Apart(stage.Eye.Angles.Y, 90f), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItGoesOnFromThereWhenTheGlideIsOver()
        {
            BattleViewStage stage = AfterGlideBegan();
            stage.Frames(3).Holds.LetGo(Holder.Scene, Things.View);
            Assert.That(Apart(stage.Frames(30), AT_270), Is.LessThan(NEARLY), "it looks from nowhere");
            stage.View.LookFrom(stage.Spot(1));
            stage.Frames(BattleViewStage.LONG);
            Assert.That(stage.YawOfPlace(), Is.EqualTo(15f).Within(NEARLY));
        }

        [Test]
        public void TheSceneIsFollowedWithinTheArc()
        {
            // 270 is beyond it, and 180 its nearer end.
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.KeepWithin(60f, 120f);
            stage.ShowScene(new Vector3(-10f, -30f, 0f));
            stage.View.AwaitGlide();
            Assert.That(Apart(stage, new Vector3(-240f, 0f, 112f)), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItAwaitsItInAWallToo()
        {
            Solid wall = MadeUpSolids.Block(new Vector3(-500f, -500f, -500f), new Vector3(500f, -200f, 500f));
            var stage = new BattleViewStage(new[] { wall });
            stage.Begin().ShowScene(new Vector3(0f, -30f, 0f));
            stage.View.AwaitGlide();
            Assert.That(Apart(stage, AT_270), Is.LessThan(NEARLY));
        }

        [Test]
        public void WithoutASceneNothingIsAwaited()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.Frames(BattleViewStage.LONG).View.AwaitGlide();
            stage.Views[Holder.Scene] = default;
            Assert.That(stage.Frames(30).YawOfPlace(), Is.EqualTo(15f).Within(NEARLY));
        }

        [Test]
        public void TheNextBattleAwaitsNothing()
        {
            BattleViewStage stage = AfterGlideBegan();
            stage.View.End();
            Vector3 first = stage.Begin().Frames(1).Eye.Place;
            Assert.That(Vector3.Distance(stage.Frames(1).Eye.Place, first), Is.GreaterThan(1f));
        }

        [Test]
        public void OutOfABattleItAwaitsNothing()
        {
            var stage = new BattleViewStage();
            stage.ShowScene(new Vector3(0f, -30f, 0f));
            stage.View.AwaitGlide();
            Assert.That(stage.Eye.FieldOfView, Is.Zero);
        }

        // It was at the side of spot 1 and looked at spot 4. The scene is seen from the yaw of 270 for the first time.
        private static BattleViewStage AfterGlideBegan()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.LookFrom(stage.Spot(1));
            stage.View.LookAt(stage.Spot(4));
            stage.Frames(3).ShowScene(new Vector3(0f, -30f, 500f));
            stage.View.AwaitGlide();
            return stage;
        }

        private static float Apart(BattleViewStage stage, Vector3 place) =>
            Vector3.Distance(stage.Eye.Place, place);
    }
}
