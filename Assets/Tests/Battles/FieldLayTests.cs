using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How the spots come into the level, and down onto its floor at height 0.</summary>
    public sealed class FieldLayTests
    {
        private const float NEARLY = 0.1f;

        [Test]
        public void EachBlockOfASpotGetsOne()
        {
            var stage = new FieldStage();
            stage.AddSpots("7 0 0 0");
            stage.AddFighterBlock(3);
            stage.AddSpots("5 100 0 0: 7 9");
            stage.Lay();
            Assert.That(stage.Battle.Spots.Select(spot => spot.Block.Number), Is.EqualTo(new[] { 7, 5 }));
            Assert.That(stage.Battle.Spots.Select(spot => spot.Entity.Number), Is.Ordered);
            Assert.That(stage.Level.Entities, Is.EquivalentTo(stage.Battle.Spots.Select(spot => spot.Entity)));
            Assert.That(stage.Battle.Spots[1].Ways.Select(way => way.To), Is.EqualTo(new[] { 7, 9 }));
        }

        [Test]
        public void ItsEntityIsThatOfTheBlock()
        {
            var stage = new FieldStage();
            stage.AddSpot(7, new Vector3(30f, 40f, 0f), new int[0], 135f, "message", "start1");
            stage.Lay();
            Entity entity = stage.Spot(7).Entity;
            Assert.That(entity.Words["message"], Is.EqualTo("start1"));
            Assert.That(entity.Words, Is.EquivalentTo(stage.Spot(7).Block.Words));
            Assert.That(entity.Angles, Is.EqualTo(new Vector3(0f, 135f, 0f)));
            Assert.That(entity.Lowest, Is.EqualTo(new Vector3(-16f)));
            Assert.That(entity.Highest, Is.EqualTo(new Vector3(16f)));
            Assert.That(entity.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(entity.Kind, Is.Null);
            Assert.That((entity.Place.X, entity.Place.Y), Is.EqualTo((30f, 40f)));
            Assert.That(entity.PlaceBefore, Is.EqualTo(entity.Place), "it does not come from anywhere");
        }

        [TestCase(0f, 0f)]
        [TestCase(60f, 0f)]
        [TestCase(-30f, 0f)]
        [TestCase(66f, 98f)]
        [TestCase(-34f, -2f)]
        public void ASpotFallsOntoTheFloor(float height, float rests)
        {
            // The last begins in the floor, which is 64 thick, and falls out of it below.
            FieldStage stage = FieldStage.With($"1 0 0 {height}");
            Assert.That(stage.Spot(1).Place.Z, Is.EqualTo(rests).Within(NEARLY));
        }

        [TestCase(Matter.Solid, 20f)]
        [TestCase(Matter.Window, 20f)]
        [TestCase(Matter.PlayerFence, 20f)]
        [TestCase(Matter.CharacterFence, 0f)]
        [TestCase(Matter.Water, 0f)]
        public void WhatHoldsItIsSolidForThePlayer(Matter matter, float rests)
        {
            var stage = new FieldStage(
                MadeUpSolids.Block(new Vector3(-50f, -50f, 10f), new Vector3(50f, 50f, 20f), matter));
            stage.AddSpots("1 0 0 0");
            stage.Lay();
            Assert.That(stage.Spot(1).Place.Z, Is.EqualTo(rests).Within(NEARLY));
        }

        [TestCase(20f, 20f)]
        [TestCase(40f, 32f)]
        public void ALiftHoldsIt(float tall, float rests)
        {
            FieldStage stage = FieldStage.WithLift(
                MadeUpSolids.Block(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, tall)));
            stage.AddSpots("1 0 0 0");
            stage.Lay();
            Assert.That(stage.Spot(1).Place.Z, Is.EqualTo(rests).Within(NEARLY));
        }

        [TestCase(Matter.Window, 20f)]
        [TestCase(Matter.PlayerFence, 20f)]
        [TestCase(Matter.CharacterFence, 0f)]
        public void WhatHoldsItIsTheSameOfALift(Matter matter, float rests)
        {
            FieldStage stage = FieldStage.WithLift(
                MadeUpSolids.Block(new Vector3(-50f, -50f, 10f), new Vector3(50f, 50f, 20f), matter));
            stage.AddSpots("1 0 0 0");
            stage.Lay();
            Assert.That(stage.Spot(1).Place.Z, Is.EqualTo(rests).Within(NEARLY));
        }

        [Test]
        public void ItFallsAsAPoint()
        {
            var stage = new FieldStage(MadeUpSolids.Block(new Vector3(2f, -50f, 0f), new Vector3(50f, 50f, 20f)));
            stage.AddSpots("1 0 0 0");
            stage.Lay();
            Assert.That(stage.Spot(1).Place.Z, Is.EqualTo(0f).Within(NEARLY));
        }

        [TestCase(20f, 20f)]
        [TestCase(31f, 31f)]
        [TestCase(40f, 32f)]
        [TestCase(64f, 32f)]
        public void SomebodyWhoIsThereHoldsIt(float tall, float rests)
        {
            var stage = new FieldStage();
            stage.AddBody(new Vector3(10f, 10f, 0f), tall);
            stage.AddSpots("1 0 0 0", "2 40 0 0");
            stage.Lay();
            Assert.That(stage.Spot(1).Place.Z, Is.EqualTo(rests).Within(NEARLY));
            Assert.That(stage.Spot(2).Place.Z, Is.EqualTo(0f).Within(NEARLY));
        }

        [Test]
        public void SpotsAreNothingToEachOther()
        {
            FieldStage stage = FieldStage.With("1 0 0 0", "2 0 0 0", "3 0 0 0");
            Assert.That(stage.Battle.Spots.Select(spot => spot.Place).Distinct().Count(), Is.EqualTo(1));
        }
    }
}
