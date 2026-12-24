using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    public sealed class GroundTests
    {
        // A box stops a little before what it meets.
        private const float NEARLY = 0.1f;

        [TestCase("clerk", "0 0 100")]
        [TestCase("hero", "0 0 100")]
        [TestCase("rat", "0 0 100")]
        [TestCase("clerk", "0 0 0.5")]
        [TestCase("clerk", "0 0 -0.5")]
        public void WhoWalksIsPutOnTheFloor(string name, string origin) =>
            AssertHeight(Enter(new WrittenMap().WithFloor(0f).With("classname", name, "origin", origin)), 0f);

        [TestCase("crate")]
        [TestCase("coin")]
        [TestCase("trunk")]
        [TestCase("ghost")]
        [TestCase("bird")]
        [TestCase("path_corner")]
        public void OthersStayWhereTheyAre(string name) =>
            Assert.That(
                Enter(new WrittenMap().WithFloor(0f).With("classname", name, "origin", "0 0 100")).Place.Z,
                Is.EqualTo(100f));

        [Test]
        public void OneWithoutAFloorIsOnlyLifted() =>
            AssertHeight(Enter(new WrittenMap().With("classname", "clerk", "origin", "0 0 100")), 101f);

        [TestCase(240f, 0f)]
        [TestCase(280f, 281f)]
        public void OnlySoFarAFloorIsLookedFor(float from, float expected) =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f).With("classname", "clerk", "origin", $"0 0 {from}")), expected);

        [Test]
        public void HeIsThereAtOnce()
        {
            Entity clerk = Enter(new WrittenMap().WithFloor(0f).With("classname", "clerk", "origin", "0 0 100"));

            Assert.That(clerk.PlaceBefore, Is.EqualTo(clerk.Place));
        }

        [TestCase(Matter.Window, 40f)]
        [TestCase(Matter.PlayerFence, 40f)]
        [TestCase(Matter.CharacterFence, 40f)]
        [TestCase(Matter.Water, 0f)]
        [TestCase(Matter.Mist, 0f)]
        public void WhatHoldsHimGoesByWhatItIs(Matter matter, float height) =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f)
                    .WithBlock(new Vector3(-50f, -50f, 30f), new Vector3(50f, 50f, 40f), matter)
                    .With("classname", "clerk", "origin", "0 0 100")),
                height);

        [Test]
        public void ABodyHoldsHimWhereItIsAtFirst()
        {
            // The door begins open: it has gone 92 up.
            WrittenMap map = new WrittenMap().WithFloor(0f)
                .WithBody(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 98f))
                .With("classname", "clerk", "origin", "0 0 200")
                .With("classname", "func_door", "model", "*2", "angle", "-1", "spawnflags", "1");

            AssertHeight(Enter(map), 190f);
        }

        [Test]
        public void ABodyThatCanBeWalkedThroughDoesNotHoldHim() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f).WithBody(new Vector3(-50f, -50f, 30f), new Vector3(50f, 50f, 40f))
                    .With("classname", "clerk", "origin", "0 0 100")
                    .With("classname", "func_wall", "model", "*2", "spawnflags", "8")),
                0f);

        [Test]
        public void HeStandsOnACrate() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f).With("classname", "clerk", "origin", "0 0 60")
                    .With("classname", "crate", "origin", "10 10 5")),
                21f);

        [Test]
        public void TwoWhoSitTooCloseStay()
        {
            Level level = EnterLevel(new WrittenMap().WithFloor(0f)
                .With("classname", "clerk", "origin", "0 0 20").With("classname", "clerk", "origin", "20 0 20"));

            Assert.That(level.Find(2).Place.Z, Is.EqualTo(21f));
            Assert.That(level.Find(3).Place.Z, Is.EqualTo(21f));
        }

        [Test]
        public void EvenOverABody() =>
            AssertHeight(
                EnterLevel(new WrittenMap()
                    .WithBody(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 10f))
                    .With("classname", "func_wall", "model", "*2").With("classname", "crate", "origin", "20 0 20")
                    .With("classname", "clerk", "origin", "0 0 20")).Find(4),
                21f);

        [Test]
        public void OneWhoBeginsInAThinFloorComesToTheNext() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f).WithFloor(100f, depth: 8f)
                    .With("classname", "clerk", "origin", "0 0 95")),
                0f);

        [Test]
        public void OneWhoDoesNotGetOutOfTheFloorStays() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f, depth: 900f).With("classname", "clerk", "origin", "0 0 -20")),
                -19f);

        [Test]
        public void OneWhoIsDeepInAPillarDoesNotComeDownToTheFloorBesideIt() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f)
                    .WithBlock(new Vector3(10f, -50f, -900f), new Vector3(50f, 50f, 200f))
                    .With("classname", "clerk", "origin", "0 0 3")),
                4f);

        [Test]
        public void OneWhoBeginsInABodyIsNotHeldByTheMap() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f).WithBody(new Vector3(-50f, -50f, 40f), new Vector3(50f, 50f, 60f))
                    .With("classname", "clerk", "origin", "0 0 50").With("classname", "func_wall", "model", "*2")),
                51f);

        [Test]
        public void ThenAnotherBodyMayStillHoldHim()
        {
            WrittenMap map = new WrittenMap().WithFloor(0f)
                .WithBody(new Vector3(-50f, -50f, 40f), new Vector3(50f, 50f, 60f))
                .WithBody(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 10f))
                .With("classname", "func_wall", "model", "*2").With("classname", "func_wall", "model", "*3")
                .With("classname", "clerk", "origin", "0 0 50");

            AssertHeight(EnterLevel(map).Find(4), 10f);
        }

        [TestCase("info_player_start")]
        [TestCase("info_party_start")]
        public void AStartGoesDownAsAPoint(string name)
        {
            // A box would come to stand on the ledge beside it.
            WrittenMap map = new WrittenMap().WithFloor(0f)
                .WithBlock(new Vector3(5f, -50f, 0f), new Vector3(50f, 50f, 40f))
                .With("classname", name, "origin", "0 0 100");

            AssertHeight(Enter(map), 0f);
        }

        [Test]
        public void ForAStartThoseAfterItAreNotThere()
        {
            WrittenMap map = new WrittenMap().WithFloor(0f)
                .WithBody(new Vector3(-50f, -50f, 30f), new Vector3(50f, 50f, 40f))
                .With("classname", "info_player_start", "origin", "0 0 100")
                .With("classname", "crate", "origin", "0 0 50").With("classname", "func_wall", "model", "*2");

            AssertHeight(Enter(map), 0f);
        }

        [Test]
        public void ABoxBeforeItHoldsAStart() =>
            AssertHeight(
                EnterLevel(new WrittenMap().WithFloor(0f)
                    .With("classname", "crate").With("classname", "info_player_start", "origin", "0 0 100")).Find(3),
                16f);

        [Test]
        public void ABodyBeforeItHoldsAStart() =>
            AssertHeight(
                EnterLevel(new WrittenMap().WithFloor(0f)
                    .WithBody(new Vector3(-50f, -50f, 30f), new Vector3(50f, 50f, 40f))
                    .With("classname", "func_wall", "model", "*2")
                    .With("classname", "info_player_start", "origin", "0 0 100")).Find(3),
                40f);

        [Test]
        public void AStartInABoxBeforeItStays() =>
            AssertHeight(
                EnterLevel(new WrittenMap().WithFloor(0f)
                    .With("classname", "crate").With("classname", "info_player_start", "origin", "0 0 8")).Find(3),
                9f);

        [Test]
        public void AStartInABodyBeforeItIsNotHeldByTheMap() =>
            AssertHeight(
                EnterLevel(new WrittenMap().WithFloor(0f)
                    .WithBody(new Vector3(-50f, -50f, 40f), new Vector3(50f, 50f, 60f))
                    .With("classname", "func_wall", "model", "*2")
                    .With("classname", "info_player_start", "origin", "0 0 50")).Find(3),
                51f);

        [Test]
        public void AStartInABodyAfterItIsHeldByTheMap() =>
            AssertHeight(
                Enter(new WrittenMap().WithFloor(0f).WithBody(new Vector3(-50f, -50f, 40f), new Vector3(50f, 50f, 60f))
                    .With("classname", "info_player_start", "origin", "0 0 50")
                    .With("classname", "func_wall", "model", "*2")),
                0f);

        private static Entity Enter(WrittenMap map) => EnterLevel(map).Find(2);

        private static Level EnterLevel(WrittenMap map) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, new Arrival());

        private static void AssertHeight(Entity entity, float expected) =>
            Assert.That(entity.Place.Z, Is.EqualTo(expected).Within(NEARLY));
    }
}
