using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>The part of the circle within which a battle's view stays.</summary>
    public sealed class BattleViewArcTests
    {
        private const float NEARLY = 0.05f;

        // From 270 over 0 to 90. The spots lie at 0, 90, 180 and 270, and 180 is as near to one end as to the other.
        [TestCase(270f, 180f, 0, 1, 0f)]
        [TestCase(270f, 180f, 0, 4, 270f)]
        [TestCase(270f, 180f, 0, 3, 270f)]
        [TestCase(270f, 180f, 15, 2, 90f)]
        [TestCase(270f, 180f, 15, 3, 270f)]
        [TestCase(270f, 180f, -15, 3, 90f)]
        [TestCase(270f, 180f, -15, 4, 270f)]
        [TestCase(60f, 70f, 0, 1, 60f)]
        [TestCase(60f, 70f, 0, 2, 90f)]
        [TestCase(60f, 70f, 0, 3, 130f)]
        [TestCase(60f, 70f, 0, 4, 130f)]
        [TestCase(60f, 70f, 15, 4, 60f)]
        [TestCase(160f, 240f, 0, 1, 0f)]
        [TestCase(160f, 240f, 0, 2, 40f)]
        [TestCase(160f, 240f, 15, 2, 160f)]
        [TestCase(0f, 0f, 0, 3, 180f)]
        [TestCase(-1f, 90f, 0, 3, 180f)]
        [TestCase(90.8f, 90f, 0, 2, 90f)]
        [TestCase(91.5f, 90f, 0, 2, 91.5f)]
        public void ItStaysWithin(float yaw, float width, int beside, int spot, float at)
        {
            var stage = new BattleViewStage("camyaw", beside.ToString());
            stage.View.KeepWithin(yaw, width);
            stage.Begin().View.LookFrom(stage.Spot(spot));
            stage.Frames(BattleViewStage.LONG);
            Assert.That(BattleViewStage.Apart(stage.YawOfPlace(), at), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItCountsAtOnceAndForAScene()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.KeepWithin(60f, 70f);
            Assert.That(stage.Frames(BattleViewStage.LONG).YawOfPlace(), Is.EqualTo(60f).Within(NEARLY));
            stage.ShowScene(new Vector3(-100f, 0f, 0f));
            Assert.That(stage.Frames(BattleViewStage.LONG).YawOfPlace(), Is.EqualTo(130f).Within(NEARLY));
        }

        [TestCase(0f, 0f)]
        [TestCase(90f, -1f)]
        [TestCase(-90f, 90f)]
        public void ItCanBeEverywhereAgain(float yaw, float width)
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.KeepWithin(60f, 70f);
            stage.View.LookFrom(stage.Spot(3));
            stage.Frames(BattleViewStage.LONG).View.KeepWithin(yaw, width);
            Assert.That(
                BattleViewStage.Apart(stage.Frames(BattleViewStage.LONG).YawOfPlace(), 195f), Is.LessThan(NEARLY));
        }

        // A scene looks from outside at one end, then at the other, and is over. So its own yaw is exactly at one end,
        // and goes a 30th of half the circle to the other.
        [TestCase(105f, 255f, 84f)]
        [TestCase(255f, 105f, 264f)]
        public void FromEndToEndItGoesToLowerYaws(float first, float second, float at)
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.KeepWithin(270f, 180f);
            stage.ShowScene(Towards(first));
            stage.Frames(1);
            stage.ShowScene(Towards(second));
            stage.Frames(1).Holds.LetGo(Holder.Scene, Things.View);
            stage.Frames(BattleViewStage.LONG, 1e-9f);
            Assert.That(BattleViewStage.Apart(stage.YawOfPlace(), at), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItStaysForTheNextBattle()
        {
            BattleViewStage stage = new BattleViewStage().Begin();
            stage.View.KeepWithin(60f, 70f);
            stage.View.End();
            stage.Begin().View.LookFrom(stage.Spot(3));
            Assert.That(stage.Frames(BattleViewStage.LONG).YawOfPlace(), Is.EqualTo(130f).Within(NEARLY));
        }

        private static Vector3 Towards(float yaw) =>
            Vector3.Transform(new Vector3(100f, 0f, 0f), Matrix4x4.CreateRotationZ(yaw * System.MathF.PI / 180f));
    }
}
