using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>What a thing does to those it names: at once, or a while later.</summary>
    public sealed class SetOffTests
    {
        private static readonly Vector3 HERE = Vector3.Zero;
        private static readonly Vector3 OPEN = new Vector3(56f, 0f, 0f);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void EverythingWithTheNameIsUsed()
        {
            Entity leader = level.AddLeader(HERE);
            Entity first = level.AddDoor("targetname", "gate");
            Entity second = level.AddDoor("targetname", "Gate");
            Entity zone = level.AddZone("trigger_multiple", HERE, "target", "GATE");

            level.Run.Touch(zone, leader);
            level.Pass(10);

            AssertNear(first.Place, OPEN);
            AssertNear(second.Place, OPEN);
        }

        [Test]
        public void ATeamIsUsedOnce()
        {
            Entity leader = level.AddLeader(HERE);
            string[] words = { "targetname", "gate", "team", "both", "spawnflags", "32" };
            Entity first = level.AddDoor(words);
            Entity second = level.AddDoor(words);
            Entity zone = level.AddZone("trigger_multiple", HERE, "target", "gate", "wait", "9");

            level.Run.Touch(zone, leader);
            level.Pass(10);

            AssertNear(first.Place, OPEN);
            AssertNear(second.Place, OPEN);
        }

        [Test]
        public void TheMessageIsForTheLeaderAlone()
        {
            Entity leader = level.AddLeader(HERE);
            Entity walker = level.AddWalker(new Vector3(300f, 0f, 0f));
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "targetname", "here", "message", "Hello", "spawnflags", "1", "sequence",
                "5:10");

            level.Run.UseNamed("here");
            level.Pass(5);
            level.Run.Touch(zone, walker);
            level.Pass(5);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:10", "entry 5:10" }));

            level.Run.Touch(zone, leader);
            level.Pass(5);
            level.Use(zone, leader);
            Assert.That(level.Requests.Asked.Count(asked => asked == "say Hello"), Is.EqualTo(2));
        }

        [Test]
        public void WhatHasADelayComesLaterButTheEntryDoesNot()
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "target", "next", "delay", "1.5", "wait", "9", "sequence", "5:10");
            level.AddZone("trigger_multiple", new Vector3(600f, 0f, 0f), "targetname", "next", "sequence", "6:10");

            level.Run.Touch(zone, leader);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:10" }));

            AssertTook(level.PassUntil(() => level.Requests.Asked.Count > 1), 15);
            level.Pass(50);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:10", "entry 6:10" }));
        }

        [Test]
        public void EachTimeItIsSetOffComesLater()
        {
            level.AddRelay("early", "next", "2");
            level.AddZone(
                "trigger_multiple", HERE, "targetname", "next", "sequence", "6:10", "wait", "0.1");

            level.Run.UseNamed("early");
            level.Pass(5);
            level.Run.UseNamed("early");
            level.Pass(50);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 6:10", "entry 6:10" }));
        }

        [Test]
        public void AUseThatWaitsIsInTheLevelUntilItIsDue()
        {
            level.AddRelay("early", "next", "2");
            int before = level.Level.Entities.Count;

            level.Run.UseNamed("early");
            Entity waiting = level.Level.Entities.Last();
            Assert.That(level.Level.Entities, Has.Count.EqualTo(before + 1));
            Assert.That(waiting.Words["classname"], Is.EqualTo("waiting_use"));
            Assert.That(waiting.Words["target"], Is.EqualTo("next"));
            Assert.That(waiting.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(waiting.Driver, Is.EqualTo(Driver.Mover));
            Assert.That(waiting.Mover.Due, Is.InRange(level.Level.Ticks + 19, level.Level.Ticks + 22));

            level.Pass(25);
            Assert.That(level.Level.Entities, Has.Count.EqualTo(before));
        }

        [Test]
        public void ARelayHandsAUseOn()
        {
            Entity door = level.AddDoor("target", "both");
            level.AddRelay("both", "one", null);
            level.AddRelay("both", "two", "1");
            Entity one = level.AddDoor("targetname", "one");
            Entity two = level.AddDoor("targetname", "two");

            level.Use(door);
            level.Pass(8);
            AssertNear(one.Place, OPEN);
            AssertNear(two.Place, Vector3.Zero);

            level.Pass(12);
            AssertNear(two.Place, OPEN);
        }

        [Test]
        public void NobodySetsOffARelayByTouch()
        {
            Entity leader = level.AddLeader(HERE);
            Entity relay = level.AddRelay("early", "gate", null);
            Entity door = level.AddDoor("targetname", "gate");

            level.Run.Touch(relay, leader);
            level.Pass(10);

            AssertNear(door.Place, Vector3.Zero);
        }

        [Test]
        public void RelaysThatNameEachOtherComeToAnEnd()
        {
            level.AddRelay("one", "two", null);
            level.AddRelay("two", "one", null);

            level.Run.UseNamed("one");
            level.Pass(5);
        }

        [Test]
        public void WhatWasTakenOutMeanwhileIsNotUsed()
        {
            level.AddRelay("early", "next", "1");
            Entity zone = level.AddZone("trigger_multiple", HERE, "targetname", "next", "sequence", "6:10");

            level.Run.UseNamed("early");
            level.Pass(5);
            level.Level.Remove(zone);
            level.Pass(20);

            Assert.That(level.Requests.Asked, Is.Empty);
        }
    }
}
