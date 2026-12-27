using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How the view of a battle comes out of a wall. Its goal is 240 along X and 112 up.</summary>
    public sealed class BattleViewWallTests
    {
        private const float NEARLY = 0.2f;

        // The line from 72 over the leader to the goal climbs by a sixth.
        [TestCase(Matter.Solid, 199f, 105.33f)]
        [TestCase(Matter.Window, 240f, 112f)]
        [TestCase(Matter.Water, 240f, 112f)]
        public void ItComesOutTowardsTheLeader(Matter matter, float x, float z) =>
            Assert.That(Vector3.Distance(PlaceBehind(Wall(200f, matter)), new Vector3(x, 0f, z)), Is.LessThan(NEARLY));

        // Something else before the solid in which it is.
        [TestCase(Matter.Window, 99f)]
        [TestCase(Matter.CharacterFence, 99f)]
        [TestCase(Matter.PlayerFence, 199f)]
        public void WhatIsBeforeTheWallStopsItToo(Matter matter, float x) =>
            Assert.That(PlaceBehind(Wall(200f), Thin(100f, matter)).X, Is.EqualTo(x).Within(NEARLY));

        // The view gets into the body of a door in the first, and in the second a door stands before the wall.
        [TestCase(800f, 200f, 199f)]
        [TestCase(200f, 100f, 99f)]
        public void BodiesOfEntitiesCountToo(float wall, float door, float x)
        {
            var stage = new BattleViewStage(new[] { Wall(wall) }, "cammovemult", "0.4");
            Entity entity = stage.Level.Add(stage.Level.Leader.Words);
            entity.Look.Body = ((MapOfBodies)stage.Level.Map).Add(Wall(door));
            entity.Stops = Stops.Body;
            stage.Level.Space = new Spaces().Enter(stage.Level);
            Assert.That(stage.Begin(Near()).Frames(2).Eye.Place.X, Is.EqualTo(x).Within(NEARLY));
        }

        [Test]
        public void ALowCeilingLowersThePointOverHim()
        {
            // The cube stops 8 under it, at 52; the line goes from 50.5 there, and is as high at 199 as this.
            var ceiling = MadeUpSolids.Block(new Vector3(-20f, -20f, 60f), new Vector3(20f, 20f, 64f));
            Vector3 place = PlaceBehind(Wall(200f), ceiling);
            Assert.That(Vector3.Distance(place, new Vector3(199f, 0f, 101.75f)), Is.LessThan(NEARLY));
        }

        [Test]
        public void WhereACubeBeginsInsideThePointIsAsHighAsEver()
        {
            // Without what is beside him the ceiling would lower it.
            var beside = MadeUpSolids.Block(new Vector3(-20f, 5f, 0f), new Vector3(20f, 20f, 100f));
            var ceiling = MadeUpSolids.Block(new Vector3(-20f, -20f, 76f), new Vector3(20f, 20f, 80f));
            Vector3 place = PlaceBehind(Wall(200f), beside, ceiling);
            Assert.That(Vector3.Distance(place, new Vector3(199f, 0f, 105.33f)), Is.LessThan(NEARLY));
        }

        [Test]
        public void ItStaysWhenThePointIsInAWallToo() =>
            Assert.That(PlaceBehind(Wall(-50f)).X, Is.EqualTo(240f).Within(NEARLY));

        [Test]
        public void ItStaysWhenOnlyThePointIsInside()
        {
            // The line would come out of this again before it meets the wall.
            var around = MadeUpSolids.Block(new Vector3(-20f, -20f, 0f), new Vector3(20f, 20f, 100f));
            Assert.That(PlaceBehind(Wall(200f), around).X, Is.EqualTo(240f).Within(NEARLY));
        }

        [Test]
        public void ItStaysInWaterBehindAWindow() =>
            Assert.That(
                PlaceBehind(Wall(200f, Matter.Water), Thin(100f, Matter.Window)).X, Is.EqualTo(240f).Within(NEARLY));

        [Test]
        public void ItStaysWhenNobodyLeads()
        {
            var stage = new BattleViewStage(new[] { Wall(200f) });
            stage.Level.Leader = null;
            Assert.That(stage.Begin(Near()).Frames(BattleViewStage.LONG).Eye.Place.X, Is.EqualTo(240f).Within(NEARLY));
        }

        [Test]
        public void NobodyIsInItsWay()
        {
            var stage = new BattleViewStage(new[] { Wall(200f) });
            foreach (float x in new[] { 0f, 100f })
            {
                Entity somebody = x == 0f ? stage.Level.Leader : stage.Level.Add(stage.Level.Leader.Words);
                somebody.PutAt(new Vector3(x, 0f, 0f), Vector3.Zero);
                somebody.Lowest = new Vector3(-16f, -16f, -30f);
                somebody.Highest = new Vector3(16f, 16f, 200f);
                somebody.Stops = Stops.Box;
            }

            Assert.That(stage.Begin(Near()).Frames(BattleViewStage.LONG).Eye.Place.X, Is.EqualTo(199f).Within(NEARLY));
        }

        [Test]
        public void TheNextFrameGoesOnFromThere()
        {
            // Half the way to the goal in each frame, and always back to the wall: a little above the line there.
            BattleViewStage stage = new BattleViewStage(new[] { Wall(200f) }, "cammovemult", "1").Begin(Near());
            Vector3 place = stage.Frames(BattleViewStage.LONG).Eye.Place;
            Assert.That(Vector3.Distance(place, new Vector3(199f, 0f, 105.5f)), Is.LessThan(NEARLY));
            stage.View.LookFrom(stage.Spot(3));
            Assert.That(stage.Frames(BattleViewStage.LONG).Eye.Place.X, Is.LessThan(-200f));
        }

        private static Eye Near() => new Eye(new Vector3(0f, 0f, 100f), Vector3.Zero, 90f);

        // So slow a speed takes it to its goal in each frame.
        private static Vector3 PlaceBehind(params Solid[] solids) =>
            new BattleViewStage(solids, "cammovemult", "0.4").Begin(Near()).Frames(2).Eye.Place;

        // Everything from there on along X.
        private static Solid Wall(float x, Matter matter = Matter.Solid) =>
            MadeUpSolids.Block(new Vector3(x, -900f, -900f), new Vector3(900f, 900f, 900f), matter);

        private static Solid Thin(float x, Matter matter) =>
            MadeUpSolids.Block(new Vector3(x, -900f, -900f), new Vector3(x + 5f, 900f, 900f), matter);
    }
}
