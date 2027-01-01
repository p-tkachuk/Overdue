using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What happens as the leader comes in: a line, another map; and what throws him.</summary>
    public sealed class WalkInTests
    {
        private static readonly Vector3 HERE = Vector3.Zero;
        private static readonly Vector3 AWAY = new Vector3(600f, 0f, 0f);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void ALineIsRunOnceAsLongAsHeStays()
        {
            level.AddLeader(HERE);
            level.AddZone("trigger_console", HERE, "command", "battle one");

            level.Stay(100);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "line battle one" }));
        }

        [Test]
        public void ALineIsRunAgainWhenHeComesBack()
        {
            Entity leader = level.AddLeader(HERE);
            level.AddZone("trigger_console", HERE, "command", "battle one");
            level.Stay(5);

            leader.PutAt(AWAY, Vector3.Zero);
            level.Stay(5);
            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(5);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "line battle one", "line battle one" }));
        }

        // It looks for him only when its wait is over.
        [Test]
        public void WhoIsBackBeforeTheWaitIsOverWasNotAway()
        {
            Entity leader = level.AddLeader(HERE);
            level.AddZone("trigger_console", HERE, "command", "battle one", "wait", "5");
            level.Stay(5);

            leader.PutAt(AWAY, Vector3.Zero);
            level.Stay(20);
            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(100);

            Assert.That(level.Requests.Asked, Has.Count.EqualTo(1));
        }

        [Test]
        public void AZoneWithoutALineDoesNothing()
        {
            level.AddLeader(HERE);
            level.AddZone("trigger_console", HERE);

            level.Stay(5);

            Assert.That(level.Requests.Asked, Is.Empty);
        }

        [Test]
        public void AnExitLeadsAwayAsHeComesIn()
        {
            Entity leader = level.AddLeader(AWAY);
            level.AddZone("trigger_changelevel", HERE, "map", "town", "target", "gate");
            level.Stay(2);
            Assert.That(level.Requests.Asked, Is.Empty);

            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(20);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "go town gate" }));
        }

        [Test]
        public void TheExitHeArrivesInDoesNotLeadBackUntilHeHasLeftIt()
        {
            Entity leader = level.AddLeader(HERE);
            level.AddZone("trigger_changelevel", HERE, "map", "town", "target", "gate");
            level.Stay(50);
            Assert.That(level.Requests.Asked, Is.Empty);

            leader.PutAt(AWAY, Vector3.Zero);
            level.Stay(5);
            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(5);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "go town gate" }));
        }

        // As the game does it: no start is called that, so he comes in at the first one.
        [Test]
        public void AnExitWithoutAStartAsksForOneThatIsNotThere()
        {
            Entity leader = level.AddLeader(AWAY);
            level.AddZone("trigger_changelevel", HERE, "map", "town");
            level.Stay(1);

            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(1);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "go town (null)" }));
        }

        [Test]
        public void AnExitWithoutAMapDoesNothing()
        {
            Entity leader = level.AddLeader(AWAY);
            level.AddZone("trigger_changelevel", HERE, "target", "gate");
            level.Stay(1);

            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(5);

            Assert.That(level.Requests.Asked, Is.Empty);
        }

        [Test]
        public void WhoLeavesTheMapStillSetsOffWhatElseHeIsIn()
        {
            Entity leader = level.AddLeader(AWAY);
            Entity exit = level.AddZone("trigger_changelevel", HERE, "map", "town", "target", "gate");
            level.AddZone("trigger_multiple", HERE, "sequence", "7:10", "delay", "0.5", "target", "door");
            Entity door = level.AddDoor("targetname", "door", "wait", "-1");
            level.Stay(2);

            leader.PutAt(HERE, Vector3.Zero);
            level.TouchZones(leader);
            level.Pass(20);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "go town gate", "entry 7:10" }));
            Assert.That(door.Mover.Stage, Is.EqualTo(Stage.Away));
        }

        [TestCase("trigger_console")]
        [TestCase("trigger_changelevel")]
        [TestCase("trigger_push")]
        public void OthersGoThroughUnheeded(string name)
        {
            level.AddLeader(AWAY);
            Entity walker = level.AddWalker(AWAY * 2f);
            Entity zone = level.AddZone(name, HERE, "command", "battle one", "map", "town", "speed", "21");
            level.Stay(2);

            walker.PutAt(HERE, Vector3.Zero);
            level.Run.Touch(zone, walker);

            Assert.That(level.Requests.Asked, Is.Empty);
        }

        [TestCase("0", "210 0 0")]
        [TestCase("90", "0 210 0")]
        [TestCase("180", "-210 0 0")]
        [TestCase("-2", "0 0 -210")]
        public void APushThrowsHimAtEachTouch(string angle, string speed)
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone("trigger_push", HERE, "speed", "21", "angle", angle);

            level.Run.Touch(zone, leader);
            level.Run.Touch(zone, leader);
            level.Pass(1);
            level.Run.Touch(zone, leader);

            string thrown = "throw " + speed;
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { thrown, thrown, thrown }));
        }
    }
}
