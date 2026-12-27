using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Who sees whom. Spot 1 is at 0, spot 2 at 200, spot 3 at 400, all on one line.</summary>
    public sealed class FieldSightTests
    {
        private const string FIRST = "1 0 0 0";
        private const string SECOND = "2 200 0 0";
        private const string THIRD = "3 400 0 0";

        // The line goes 15 units above the spots, which lie a little above the floor.
        [TestCase(Matter.Solid, 14f, true)]
        [TestCase(Matter.Solid, 16f, false)]
        [TestCase(Matter.Window, 16f, false)]
        [TestCase(Matter.PlayerFence, 16f, true)]
        [TestCase(Matter.CharacterFence, 16f, true)]
        [TestCase(Matter.Water, 16f, true)]
        public void AWallIsInTheWay(Matter matter, float height, bool isClear)
        {
            var stage = new FieldStage(
                MadeUpSolids.Block(new Vector3(90f, -50f, 0f), new Vector3(100f, 50f, height), matter));
            stage.AddSpots(FIRST, SECOND);
            stage.Lay();
            Assert.That(stage.IsClear(1, 2), Is.EqualTo(isClear));
            Assert.That(stage.IsClear(2, 1), Is.EqualTo(isClear));
            Assert.That(stage.CanShoot(1, 2), Is.EqualTo(isClear));
        }

        [Test]
        public void ABeamAboveIsNot()
        {
            var stage = new FieldStage(MadeUpSolids.Block(new Vector3(90f, -50f, 16f), new Vector3(100f, 50f, 99f)));
            stage.AddSpots(FIRST, SECOND);
            stage.Lay();
            Assert.That(stage.IsClear(1, 2), Is.True);
        }

        [TestCase(50f)]
        [TestCase(0f)]
        public void WhoStandsBetweenIsInTheWay(float health)
        {
            FieldStage stage = FieldStage.With(FIRST, SECOND, THIRD);
            stage.AddFighter(1);
            Fighter between = stage.AddFighter(2, Side.Party, health);
            stage.AddFighter(3);
            Assert.That(stage.IsClear(1, 3), Is.False);
            Assert.That(stage.CanShoot(1, 3), Is.False);
            Assert.That(stage.IsClear(1, 2), Is.True);
            Assert.That(stage.IsClear(1, 3, between), Is.True);
            Assert.That(stage.IsClear(1, 3, stage.Battle.At(stage.Spot(1))), Is.False);
            between.Body.Stops = Stops.Nothing;
            Assert.That(stage.IsClear(1, 3), Is.True);
        }

        [Test]
        public void SoIsSomebodyWhoDoesNotFight()
        {
            FieldStage stage = FieldStage.With(FIRST, SECOND);
            stage.AddBody(new Vector3(100f, 0f, 0f));
            Assert.That(stage.IsClear(1, 2), Is.False);
        }

        [TestCase(Matter.Solid, false)]
        [TestCase(Matter.Window, false)]
        [TestCase(Matter.PlayerFence, true)]
        [TestCase(Matter.Water, true)]
        public void SoIsALift(Matter matter, bool isClear)
        {
            FieldStage stage = FieldStage.WithLift(
                MadeUpSolids.Block(new Vector3(90f, -50f, 0f), new Vector3(100f, 50f, 40f), matter));
            stage.AddSpots(FIRST, SECOND);
            stage.Lay();
            Assert.That(stage.IsClear(1, 2), Is.EqualTo(isClear));
        }

        [TestCase(50f)]
        [TestCase(0f)]
        public void WhoIsOnTheFirstSpotIsNotEvenBeforeIt(float health)
        {
            FieldStage stage = FieldStage.With(FIRST, SECOND, THIRD);
            stage.AddFighter(1, Side.Enemy, health).Body.PutAt(new Vector3(30f, 0f, 0f), Vector3.Zero);
            Assert.That(stage.IsClear(1, 2), Is.True);
            Assert.That(stage.IsClear(2, 1), Is.True, "there it has arrived");
            Fighter between = stage.AddFighter(2);
            Assert.That(stage.IsClear(1, 3, between), Is.True, "neither of the two");
        }

        [Test]
        public void WhatItBeginsInDoesNotStopIt()
        {
            var stage = new FieldStage(MadeUpSolids.Block(new Vector3(-9f, -9f, 0f), new Vector3(9f, 9f, 99f)));
            stage.AddSpots("1 0 0 -32", SECOND);
            stage.Lay();
            Assert.That(stage.IsClear(2, 1), Is.False);
            Assert.That(stage.IsClear(1, 2), Is.True);
            stage.AddBody(new Vector3(5f, 0f, 0f));
            Assert.That(stage.IsClear(1, 2), Is.True);
        }

        [Test]
        public void ItIsAimedAtWhereSomebodyStands()
        {
            // Between the spots is a wall; he stands beside it.
            var stage = new FieldStage(MadeUpSolids.Block(new Vector3(90f, -50f, 0f), new Vector3(100f, 5f, 99f)));
            stage.AddSpots(FIRST, SECOND);
            stage.Lay();
            Fighter aside = stage.AddFighter(2);
            Assert.That(stage.IsClear(1, 2), Is.False);
            aside.Body.PutAt(new Vector3(200f, 40f, 0f), Vector3.Zero);
            Assert.That(stage.IsClear(1, 2), Is.True);
            Assert.That(stage.IsClear(2, 1), Is.False, "it begins at the spot");
            aside.Body = null;
            Assert.That(stage.IsClear(1, 2), Is.False);
        }

        [Test]
        public void ItHasArrivedAtHisBox()
        {
            // A post in the middle of who is aimed at.
            var stage = new FieldStage(MadeUpSolids.Block(new Vector3(190f, -5f, 0f), new Vector3(195f, 5f, 99f)));
            stage.AddSpots(FIRST, SECOND);
            stage.Lay();
            Assert.That(stage.IsClear(1, 2), Is.False);
            stage.AddFighter(2);
            Assert.That(stage.IsClear(1, 2), Is.True);
        }

        [Test]
        public void ASpotDoesNotSeeItself()
        {
            FieldStage stage = FieldStage.With(FIRST);
            Assert.That(stage.IsClear(1, 1), Is.False);
            Assert.That(stage.CanShoot(1, 1), Is.False);
        }

        [TestCase(1849f, true)]
        [TestCase(1851f, false)]
        public void OneShootsOnlySoFar(float distance, bool can)
        {
            // It goes by the spots, and not by where he stands.
            FieldStage stage = FieldStage.With(FIRST, $"2 0 {distance} 0");
            stage.AddFighter(2).Body.PutAt(new Vector3(0f, 1850f, 0f), Vector3.Zero);
            Assert.That(stage.CanShoot(1, 2), Is.EqualTo(can));
            Assert.That(stage.IsClear(1, 2), Is.True);
        }

        [Test]
        public void ItGoesByWhereTheSpotIsNow()
        {
            var stage = new FieldStage(MadeUpSolids.Block(new Vector3(90f, -50f, 0f), new Vector3(100f, 50f, 99f)));
            stage.AddSpots(FIRST, SECOND);
            stage.Lay();
            stage.Spot(1).Entity.MoveTo(new Vector3(0f, 0f, 200f), Vector3.Zero);
            stage.Spot(2).Entity.MoveTo(new Vector3(200f, 0f, 200f), Vector3.Zero);
            Assert.That(stage.IsClear(1, 2), Is.True);
        }
    }
}
