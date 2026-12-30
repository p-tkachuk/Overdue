using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>Those who stand on what moves, and what stops it.</summary>
    public sealed class RiderTests
    {
        // On the platform of these tests, which is about 0 0 0.
        private static readonly Vector3 ON_IT = new Vector3(20f, 10f, OVER);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void WhoStandsOnItGoesWithIt()
        {
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            Entity leader = level.AddLeader(ON_IT);
            Entity walker = level.AddWalker(new Vector3(-30f, -30f, OVER));

            level.Use(lift);
            level.Pass(20);

            AssertNear(lift.Place, new Vector3(0f, 0f, 100f));
            AssertNear(leader.Place, ON_IT + new Vector3(0f, 0f, 100f), 0.1f);
            AssertNear(walker.Place, new Vector3(-30f, -30f, 100f + OVER), 0.1f);
        }

        [Test]
        public void HeIsDrawnOnIt()
        {
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88");
            Entity leader = level.AddLeader(ON_IT);
            level.Use(lift);
            level.PassUntil(() => lift.Place.Z > 0f);

            level.Pass(1);

            Assert.That(leader.PlaceBefore.Z, Is.EqualTo(lift.PlaceBefore.Z).Within(0.1f));
            Assert.That(leader.Place.Z, Is.EqualTo(lift.Place.Z).Within(0.1f));
        }

        [Test]
        public void HeGoesDownWithItToo()
        {
            Entity lift = level.AddPlatform("func_door", "angle", "-2", "lip", "-88", "wait", "-1");
            Entity leader = level.AddLeader(ON_IT);

            level.Use(lift);
            level.Pass(20);

            AssertNear(leader.Place, ON_IT - new Vector3(0f, 0f, 100f), 0.1f);
        }

        [Test]
        public void HeGoesSidewaysWithIt()
        {
            Entity sledge = level.AddPlatform("func_door", "angle", "90", "lip", "-98", "wait", "-1");
            Entity leader = level.AddLeader(ON_IT);

            level.Use(sledge);
            level.Pass(40);

            AssertNear(sledge.Place, new Vector3(0f, 200f, 0f));
            AssertNear(leader.Place, ON_IT + new Vector3(0f, 200f, 0f), 0.1f);
        }

        [Test]
        public void WhoStandsOnTheFloorBesideItOrInTheAirStays()
        {
            level.AddBlock(new Vector3(50f, -500f, -10f), new Vector3(500f, 500f, 0f));
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            var beside = new Vector3(100f, 0f, OVER);
            var above = new Vector3(0f, 0f, 300f);
            Entity leader = level.AddLeader(beside);
            Entity walker = level.AddWalker(above);

            level.Use(lift);
            level.Pass(20);

            AssertNear(leader.Place, beside);
            AssertNear(walker.Place, above);
        }

        [Test]
        public void OneWhomASceneHasStays()
        {
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            Entity walker = level.AddWalker(ON_IT);
            walker.Take(Driver.Scene);

            level.Use(lift);
            level.Pass(20);

            AssertNear(walker.Place, ON_IT);
        }

        [Test]
        public void OneWhoWalksBehindTheLeaderStaysAsInTheGame()
        {
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            var place = new Vector3(-30f, -30f, OVER);
            Entity walker = level.AddWalker(place);
            walker.Stops = Stops.Nothing;
            walker.Walk = new WalkState { Follows = level.AddLeader(ON_IT) };

            level.Use(lift);
            level.Pass(20);

            AssertNear(walker.Place, place);
        }

        [Test]
        public void AThingOnItStays()
        {
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            Entity crate = level.Add("crate");
            crate.Lowest = new Vector3(-8f, -8f, 0f);
            crate.Highest = new Vector3(8f, 8f, 16f);
            crate.Stops = Stops.Box;
            crate.PutAt(ON_IT, Vector3.Zero);

            level.Use(lift);
            level.Pass(20);

            AssertNear(crate.Place, ON_IT);
        }

        [Test]
        public void OnATurningBodyHeGoesAroundWithItAndLooksWhereItTurns()
        {
            Entity wheel = level.AddPlatform("func_rotating", "targetname", "wheel");
            Entity leader = level.AddLeader(new Vector3(30f, 0f, OVER), 20f);

            level.Run.UseNamed("wheel");
            level.PassUntil(() => wheel.Angles.Y > 89.99f, 20);

            Assert.That(wheel.Angles.Y, Is.EqualTo(90f).Within(NEARLY));
            AssertNear(leader.Place, new Vector3(0f, 30f, OVER), 0.1f);
            Assert.That(leader.Angles.Y, Is.EqualTo(110f).Within(0.1f));
            Assert.That(leader.Angles.X, Is.EqualTo(0f));
        }

        // A platform that tilts comes up under him on one side.
        [Test]
        public void OnATiltingBodyHeStaysOnTop()
        {
            Entity seesaw = level.AddPlatform(
                "func_door_rotating", "spawnflags", "130", "distance", "8", "speed", "20");
            Entity leader = level.AddLeader(new Vector3(30f, 0f, OVER));

            level.Use(seesaw);
            level.PassUntil(() => seesaw.Angles.X < -7.99f, 10);

            Assert.That(leader.Place.X, Is.EqualTo(30f).Within(2f));
            Assert.That(leader.Place.Z, Is.InRange(3f, 9f));
        }

        [Test]
        public void ADoorGoesThroughWhoStandsInItsWay()
        {
            level.AddFloor(0f);
            Entity door = level.AddDoor("wait", "-1");
            var place = new Vector3(190f, 204f, OVER);
            Entity leader = level.AddLeader(place);

            level.Use(door);
            level.Pass(10);

            AssertNear(door.Place, new Vector3(56f, 0f, 0f));
            AssertNear(leader.Place, place);
        }

        // Under a ceiling 100 units above the platform there is no room for him above 36.
        [Test]
        public void ADoorThatOpensAndHasNoRoomForHimShutsAgain()
        {
            level.AddBlock(new Vector3(-500f, -500f, 100f), new Vector3(500f, 500f, 200f));
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "spawnflags", "32");
            Entity leader = level.AddLeader(ON_IT);

            level.Use(lift);
            float highest = 0f;
            for (int tick = 0; tick < 30; tick++)
            {
                level.Pass(1);
                highest = Math.Max(highest, lift.Place.Z);
            }

            Assert.That(highest, Is.InRange(10f, 40f));
            AssertNear(lift.Place, Vector3.Zero);
            AssertNear(leader.Place, ON_IT, 0.1f);
        }

        // It goes 100 units down and stays there for a second. As it shuts there is a ceiling over him.
        [Test]
        public void ADoorThatShutsAndHasNoRoomForHimOpensAgain()
        {
            var down = new Vector3(0f, 0f, -100f);
            level.AddBlock(new Vector3(-500f, -500f, 0f), new Vector3(500f, 500f, 100f));
            Entity lift = level.AddPlatform("func_door", "angle", "-2", "lip", "-88", "wait", "1");
            level.Use(lift);
            level.PassUntil(() => Vector3.Distance(lift.Place, down) < NEARLY);
            level.AddLeader(down + ON_IT);

            level.PassUntil(() => lift.Mover.Stage == Stage.Returning, 15);
            level.PassUntil(() => lift.Mover.Stage == Stage.Leaving, 10);
            Assert.That(lift.Place.Z, Is.LessThan(-50f));

            level.PassUntil(() => Vector3.Distance(lift.Place, down) < NEARLY, 15);
        }

        [Test]
        public void SomebodyElseWithoutRoomStopsNothing()
        {
            level.AddBlock(new Vector3(-500f, -500f, 100f), new Vector3(500f, 500f, 200f));
            Entity lift = level.AddPlatform("func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            level.AddWalker(ON_IT);

            level.Use(lift);
            level.Pass(20);

            AssertNear(lift.Place, new Vector3(0f, 0f, 100f));
        }

        // The wall is in his way, but he has room where he is: the platform slides away under him.
        [Test]
        public void WhereAWallIsInHisWayHeStaysBehind()
        {
            level.AddBlock(new Vector3(-500f, 60f, 20f), new Vector3(500f, 80f, 500f));
            Entity sledge = level.AddPlatform("func_door", "angle", "90", "lip", "-98", "wait", "-1");
            Entity leader = level.AddLeader(new Vector3(0f, 0f, OVER));

            level.Use(sledge);
            level.Pass(40);

            AssertNear(sledge.Place, new Vector3(0f, 200f, 0f));
            Assert.That(leader.Place.Y, Is.InRange(33f, 44f));
        }

        [Test]
        public void WhenOneOfATeamIsStoppedAllStandStill()
        {
            level.AddBlock(new Vector3(-500f, -500f, 100f), new Vector3(500f, 500f, 200f));
            Entity lift = level.AddPlatform(
                "func_door", "angle", "-1", "lip", "-88", "wait", "-1", "team", "both", "speed", "20");
            Entity other = level.AddDoor("angle", "-1", "wait", "-1", "team", "both", "lip", "0");
            level.AddLeader(ON_IT);

            level.Use(lift);
            level.Pass(200);

            Assert.That(lift.Place.Z, Is.InRange(10f, 40f));
            Assert.That(other.Place.Z / 92f, Is.EqualTo(lift.Place.Z / 100f).Within(0.01f));
        }

        // Only the leader stops at a fence for players; nobody rides on a body that lets him through.
        [TestCase(Matter.PlayerFence, true, 100f)]
        [TestCase(Matter.CharacterFence, true, 0f)]
        [TestCase(Matter.Window, true, 100f)]
        [TestCase(Matter.PlayerFence, false, 0f)]
        [TestCase(Matter.CharacterFence, false, 100f)]
        [TestCase(Matter.Window, false, 100f)]
        public void WhatABodyIsMadeOfSaysWhoStandsOnIt(Matter matter, bool isLeader, float way)
        {
            Entity lift = level.AddMadeOf(matter, "func_door", "angle", "-1", "lip", "-88", "wait", "-1");
            Entity rider = isLeader ? level.AddLeader(ON_IT) : level.AddWalker(ON_IT);

            level.Use(lift);
            level.Pass(20);

            Assert.That(rider.Place.Z, Is.EqualTo(OVER + way).Within(0.1f));
        }
    }
}
