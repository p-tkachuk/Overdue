using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Zones that set something off while somebody is in them.</summary>
    public sealed class ZoneTests
    {
        private static readonly Vector3 HERE = Vector3.Zero;
        private static readonly Vector3 AWAY = new Vector3(600f, 0f, 0f);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void ItGoesOffAtOnceWhenTheLeaderTouchesIt()
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone("trigger_multiple", HERE, "sequence", "5:10");

            level.Run.Touch(zone, leader);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:10" }));
        }

        [TestCase(null, 20, 10)]
        [TestCase("0", 20, 10)]
        [TestCase("1", 30, 3)]
        [TestCase("30", 290, 1)]
        public void WhileHeStaysItGoesOffAgainAfterItsRest(string wait, int ticks, int times)
        {
            level.AddLeader(HERE);
            level.AddZone("trigger_multiple", HERE, wait == null
                ? new[] { "sequence", "5:10" } : new[] { "sequence", "5:10", "wait", wait });

            level.Stay(ticks);

            Assert.That(level.Requests.Asked, Has.Count.EqualTo(times));
        }

        [Test]
        public void WhatComesFirst()
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "touchconsole", "fog 1", "sequence", "5:10", "target", "next", "message",
                "Hello");
            level.AddZone("trigger_multiple", AWAY, "targetname", "next", "sequence", "6:10");

            level.Run.Touch(zone, leader);

            Assert.That(
                level.Requests.Asked, Is.EqualTo(new[] { "say Hello", "entry 6:10", "entry 5:10", "line fog 1" }));
        }

        [Test]
        public void AUseSetsItOffAndItRestsThen()
        {
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "targetname", "here", "sequence", "5:10", "wait", "2");

            level.Use(zone);
            level.Run.UseNamed("here");
            level.Pass(10);
            level.Run.UseNamed("here");
            level.Pass(15);
            level.Run.UseNamed("here");

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:10", "entry 5:10" }));
        }

        [TestCase(null, true, false)]
        [TestCase("1", true, true)]
        [TestCase("2", false, false)]
        [TestCase("3", false, true)]
        public void TheFlagsSayWhoSetsItOff(string flags, bool leaderDoes, bool othersDo)
        {
            Entity leader = level.AddLeader(HERE);
            Entity walker = level.AddWalker(HERE);
            string[] words = { "sequence", "5:10", "spawnflags", flags ?? "0" };
            Entity first = level.AddZone("trigger_multiple", HERE, words);
            Entity second = level.AddZone("trigger_multiple", HERE, words);

            level.Run.Touch(first, leader);
            Assert.That(level.Requests.Asked, Has.Count.EqualTo(leaderDoes ? 1 : 0));

            level.Requests.Asked.Clear();
            level.Run.Touch(second, walker);
            Assert.That(level.Requests.Asked, Has.Count.EqualTo(othersDo ? 1 : 0));
        }

        [Test]
        public void WhoDoesNotWalkSetsOffNothing()
        {
            Entity flyer = level.AddFlyer(HERE);
            Entity zone = level.AddZone("trigger_multiple", HERE, "sequence", "5:10", "spawnflags", "1");

            level.Run.Touch(zone, flyer);

            Assert.That(level.Requests.Asked, Is.Empty);
        }

        [Test]
        public void OneThatSleepsIsWokenByItsFirstUse()
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "targetname", "here", "sequence", "5:10", "spawnflags", "4");
            zone.Stops = Stops.Nothing;

            level.Run.UseNamed("here");
            Assert.That(level.Requests.Asked, Is.Empty);
            Assert.That(zone.Stops, Is.EqualTo(Stops.Zone));

            level.Run.Touch(zone, leader);
            level.Pass(10);
            level.Run.UseNamed("here");
            Assert.That(level.Requests.Asked, Has.Count.EqualTo(2));
        }

        [Test]
        public void WhatGoesOffOnceIsGoneThen()
        {
            level.AddLeader(HERE);
            Entity zone = level.AddZone("trigger_once", HERE, "sequence", "5:10");

            level.Stay(100);

            Assert.That(level.Requests.Asked, Has.Count.EqualTo(1));
            Assert.That(level.Level.Entities, Has.No.Member(zone));
        }

        [Test]
        public void OthersDoNotSetOffWhatGoesOffOnce()
        {
            Entity walker = level.AddWalker(HERE);
            Entity zone = level.AddZone("trigger_once", HERE, "sequence", "5:10");

            level.Run.Touch(zone, walker);
            level.Pass(5);

            Assert.That(level.Requests.Asked, Is.Empty);
            Assert.That(level.Level.Entities, Has.Member(zone));
        }

        [Test]
        public void ZonesThatSetEachOtherOffComeToAnEnd()
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "targetname", "one", "target", "two", "delay", "0.1");
            level.AddZone("trigger_multiple", AWAY, "targetname", "two", "target", "one", "sequence", "5:10");

            level.Run.Touch(zone, leader);
            level.Pass(100);

            Assert.That(level.Requests.Asked.Count(), Is.LessThan(100));
        }
    }
}
