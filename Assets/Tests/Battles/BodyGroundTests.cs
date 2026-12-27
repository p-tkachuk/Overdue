using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How somebody is put on his spot without walking there, and down to the ground.</summary>
    internal sealed class BodyGroundTests
    {
        private const float GAP = 0.03125f;

        [TestCase(-20f, -20f + GAP)]
        [TestCase(31f, 31f + GAP, Description = "He is lifted out of the floor first.")]
        [TestCase(-63f, -63f + GAP)]
        [TestCase(-65f, 32f, Description = "It is too far down: he stays where he was lifted to.")]
        [TestCase(null, 32f)]
        public void HeFallsFromALittleAbove(float? floor, float height)
        {
            var stage = new BodyStage();
            stage.Ground.Floor = floor;
            Assert.AreEqual(height, SettleOne(stage).Z, 0.001f);
        }

        [TestCase(true, 32f)]
        [TestCase(false, GAP, Description = "He falls out of it.")]
        public void InAWallHeStaysWhereHeWasLiftedTo(bool isThick, float height)
        {
            var stage = new BodyStage();
            stage.Ground.HasWall = true;
            stage.Ground.IsWallThick = isThick;
            Assert.AreEqual(height, SettleOne(stage).Z, 0.001f);
        }

        [TestCase(10f, 32f, Description = "He began in the other one.")]
        [TestCase(-45f, 5f + GAP, Description = "He stands on his head.")]
        [TestCase(-51f, GAP, Description = "All of him is under the floor.")]
        public void SomebodyCanBeInTheWay(float height, float result)
        {
            var stage = new BodyStage();
            stage.AddToLevel("monster_ox", new Vector3(515f, 0f, height));
            Assert.AreEqual(result, SettleOne(stage).Z, 0.001f);
        }

        [Test]
        public void HeFallsWithHisBoxOnWhatHoldsThePlayer()
        {
            var stage = new BodyStage();
            stage.Ground.Floor = -10f;
            stage.AddSpot(1, new Vector3(500f, 0f, 0f));
            Fighter who = stage.Bring(stage.Other("rat", stage.Spot(1)));
            who.Body.Lowest = new Vector3(-10f, -10f, -6f);

            stage.Stage.Settle(new[] { who });

            const Matter GROUND = Matter.Solid | Matter.Window | Matter.PlayerFence;
            Assert.AreEqual(-4f + GAP, who.Body.Place.Z, 0.001f);
            Assert.AreEqual(GROUND, stage.Ground.Obstacles.OfMap);
            Assert.AreEqual(GROUND | Matter.Somebody, stage.Ground.Obstacles.OfEntities);
            Assert.AreSame(who.Body, stage.Ground.Obstacles.Except);
            Assert.IsNull(stage.Ground.Obstacles.Passes);
        }

        [Test]
        public void TwoChangePlacesBeforeEitherIsLetDown()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, new Vector3(500f, 0f, 10f), 45f);
            stage.AddSpot(2, new Vector3(600f, 0f, 10f), 45f);
            Fighter one = stage.Bring(stage.Other("tree nomove", stage.Spot(2)));
            Fighter two = stage.Bring(stage.Member("Vex"));
            two.Spot = stage.Spot(1);
            two.Member.Health = 0f;
            one.Body.PutAt(new Vector3(500f, 0f, GAP), new Vector3(0f, 10f, 0f));
            two.Body.PutAt(new Vector3(600f, 0f, GAP), new Vector3(0f, 20f, 0f));
            one.Body.Animation.Ask(new Act("roar_a", ActKind.Loop));
            two.Body.Animation.Ask(new Act("die_a", ActKind.Hold));
            stage.Level.Ticks++;

            stage.Stage.Settle(new[] { one, two });

            Assert.AreEqual(new Vector3(600f, 0f, GAP), one.Body.Place);
            Assert.AreEqual(new Vector3(500f, 0f, GAP), two.Body.Place);
            Assert.AreEqual((10f, 20f), (one.Body.Angles.Y, two.Body.Angles.Y));
            Assert.AreEqual(new Vector3(500f, 0f, GAP), one.Body.PlaceBefore, "He is drawn on his way there.");
            Assert.IsFalse(one.Body.Animation.IsAsked || two.Body.Animation.IsAsked);
        }

        [TestCase("rat", 10f, true)]
        [TestCase("rat", 0f, false)]
        [TestCase("tree nomove", 10f, false)]
        public void AfterHisTurnHeStandsOnHisSpotAgain(string record, float health, bool isMoved)
        {
            var stage = new BodyStage();
            stage.AddSpot(1, new Vector3(500f, 0f, 10f), 45f);
            Fighter who = stage.Bring(stage.Other(record, stage.Spot(1), health));
            var beside = new Vector3(480f, 9f, 3f);
            who.Body.PutAt(beside, new Vector3(0f, 10f, 0f));
            who.Body.Animation.Ask(new Act("laugh_a", ActKind.Once));
            stage.Level.Ticks++;

            stage.Stage.GoBack(who);

            Assert.AreEqual(isMoved ? new Vector3(500f, 0f, 3f) : beside, who.Body.Place);
            Assert.AreEqual(beside, who.Body.PlaceBefore);
            Assert.AreEqual(10f, who.Body.Angles.Y);
            Assert.IsTrue(who.Body.Animation.IsAsked);
            Assert.IsEmpty(stage.Walks.Asked);
        }

        // On a spot at height 0 whose entity looks another way than he does.
        private static Vector3 SettleOne(BodyStage stage)
        {
            stage.AddSpot(1, new Vector3(500f, 0f, 0f), 45f);
            Fighter who = stage.Bring(stage.Other("rat", stage.Spot(1)));
            stage.Stage.Settle(new[] { who });
            Assert.AreEqual((500f, 0f, 0f), (who.Body.Place.X, who.Body.Place.Y, who.Body.Angles.Y));
            return who.Body.Place;
        }
    }
}
