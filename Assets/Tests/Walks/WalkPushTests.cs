using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How somebody gets out of the leader's way.</summary>
    [TestFixture]
    internal sealed class WalkPushTests
    {
        private static readonly Vector3 HERE = new Vector3(40f, 0f, 0f);

        private readonly struct Meeting
        {
            public Meeting(string target, Nature nature)
            {
                Street = new Street();
                Leader = Street.AddLeader(Vector3.Zero);
                Who = Street.AddSomebody(target, HERE, nature: nature, words: new[] { "norandom", "1" });
            }

            public Street Street { get; }

            public Entity Leader { get; }

            public Entity Who { get; }

            public Vector3 Push(int times = 1)
            {
                for (int time = 0; time < times; time++)
                {
                    Street.Run.Push(Who, Leader);
                }

                return Who.Place - HERE - new Vector3(0f, 0f, Street.OVER);
            }
        }

        // A target is enough, also when no corner has the name.
        [TestCase("nowhere", Nature.Character, 4f)]
        [TestCase("nowhere", Nature.Member, 4f)]
        [TestCase("nowhere", Nature.Flyer, 4f)]
        [TestCase("nowhere", Nature.Scavenger, 0f)]
        [TestCase("nowhere", Nature.Thing, 0f)]
        [TestCase("", Nature.Character, 0f)]
        [TestCase(null, Nature.Character, 0f)]
        public void WhoHasATargetGivesWay(string target, Nature nature, float expected)
        {
            var meeting = new Meeting(target, nature);
            Vector3 way = meeting.Push();
            Assert.That(way.X, Is.EqualTo(expected).Within(0.01f));
            Assert.That(way.Y, Is.Zero.Within(0.01f));
        }

        [Test]
        public void HeGoesStraightAwayFromTheLeader()
        {
            var meeting = new Meeting("nowhere", Nature.Character);
            meeting.Leader.PutAt(new Vector3(40f, 30f, 0f), Vector3.Zero);
            meeting.Who.PutAt(meeting.Who.Place, new Vector3(0f, 77f, 0f));
            Vector3 way = meeting.Push(3);
            Assert.That(way.Y, Is.EqualTo(-12f).Within(0.05f));
            Assert.That(meeting.Who.Angles.Y, Is.EqualTo(77f), "He does not turn.");
        }

        [Test]
        public void HeIsDrawnGoing()
        {
            var meeting = new Meeting("nowhere", Nature.Character);
            meeting.Street.Pass(3);
            Vector3 before = meeting.Who.Place;
            meeting.Push(2);
            Assert.That(meeting.Who.PlaceBefore, Is.EqualTo(before));
        }

        [TestCase(Matter.Solid, false)]
        [TestCase(Matter.PlayerFence, false)]
        [TestCase(Matter.CharacterFence, true)]
        public void HeIsNotPushedThroughWalls(Matter matter, bool passes)
        {
            var meeting = new Meeting("nowhere", Nature.Character);
            meeting.Street.Build(new Vector3(60f, -50f, 0f), new Vector3(70f, 50f, 100f), matter);
            Assert.That(meeting.Push(5).X, passes ? Is.EqualTo(20f).Within(0.05f) : Is.EqualTo(0f).Within(0.05f));
        }

        [TestCase(30f, false, true)]
        [TestCase(90f, false, false)]
        [TestCase(30f, true, false)]
        public void HeTouchesTheZonesThatHeIsPushedInto(float place, bool isRefused, bool touches)
        {
            var meeting = new Meeting("nowhere", Nature.Character);
            Entity zone = meeting.Street.AddZone(new Vector3(place, 0f, 0f), new Vector3(place + 10f, 10f, 10f));
            if (isRefused)
            {
                meeting.Street.Build(new Vector3(58f, -50f, 0f), new Vector3(70f, 50f, 100f));
            }

            meeting.Push();
            Assert.That(meeting.Street.Movers.Touched, touches ? Is.EqualTo(new[] { (zone, meeting.Who) }) : Is.Empty);
        }

        [TestCase("nowhere")]
        [TestCase("far")]
        [TestCase("nowhere", Stage.Away)]
        public void HeUsesADoorThatHeIsPushedInto(string target, Stage stage = Stage.Home)
        {
            var meeting = new Meeting(target, Nature.Character);
            Street street = meeting.Street;
            street.AddCorner("far", new Vector3(40f, 900f, 0f), "target", "home");
            street.AddCorner("home", new Vector3(40f, 0f, 0f), "target", "far");
            Entity door = street.AddBody(
                "func_door", new Vector3(58f, -50f, 0f), new Vector3(66f, 50f, 90f), "sequence", "9999:9999");
            door.Mover = new Motion { Stage = stage };
            Assert.That(meeting.Push(), Is.EqualTo(Vector3.Zero));
            Assert.That(street.Movers.Used, Is.EqualTo(new[] { (door, meeting.Who) }));
            meeting.Leader.PutAt(new Vector3(0f, -900f, 0f), Vector3.Zero);
            street.Pass(8);
            Assert.That(meeting.Who.Place.Y, Is.Zero, "He waits for it.");
            street.Pass(12);
            Assert.That(meeting.Who.Place.Y, target == "far" ? Is.GreaterThan(30f) : Is.Zero);
        }

        [Test]
        public void HeIsNotPushedIntoOthers()
        {
            var meeting = new Meeting("nowhere", Nature.Character);
            meeting.Street.AddSomebody(null, HERE + new Vector3(38f, 0f, 0f));
            Assert.That(meeting.Push(5).X, Is.EqualTo(4f).Within(0.01f));
        }

        [Test]
        public void WhoWalksGoesOnFromThere()
        {
            var street = new Street();
            Entity leader = street.AddLeader(new Vector3(100f, 34f, 0f));
            street.AddCorner("far", new Vector3(900f, 0f, 0f), "target", "home");
            street.AddCorner("home", Vector3.Zero, "target", "far");
            Entity who = street.AddWalker("far", new Vector3(80f, 0f, 0f));
            street.Pass(5);
            Vector3 place = who.Place;
            Vector3 speed = who.Velocity;
            for (int time = 0; time < 5; time++)
            {
                street.Run.Push(who, leader);
            }

            Assert.That(Street.Between(place, who.Place), Is.EqualTo(20f).Within(0.05f));
            Assert.That(who.Velocity, Is.EqualTo(speed));
            Vector3 there = who.Place;
            street.Pass();
            Assert.That(Street.Between(there, who.Place), Is.EqualTo(8f).Within(0.1f));
        }

        [TestCase(Driver.Keys, true)]
        [TestCase(Driver.Scene, false)]
        [TestCase(Driver.Battle, false)]
        public void WhomOthersDriveStays(Driver driver, bool gives)
        {
            var meeting = new Meeting("nowhere", Nature.Character);
            meeting.Who.Take(driver);
            Assert.That(meeting.Push().X, Is.EqualTo(gives ? 4f : 0f).Within(0.01f));
        }

        [Test]
        public void WhoIsKeptGivesWayToo()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.AddRound(new Vector3(900f, 0f, 0f), new Vector3(900f, 200f, 0f));
            Entity who = street.AddWalker("c0", HERE);
            street.Enter();
            who.Walk.IsKept = true;
            street.Run.Push(who, leader);
            Assert.That(who.Place.X, Is.EqualTo(44f).Within(0.01f));
        }

        [Test]
        public void PushingAThingIsNoTrouble()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity door = street.AddBody(
                "func_door", new Vector3(20f, -40f, 0f), new Vector3(28f, 40f, 90f), "target", "a");
            Assert.That(() => street.Run.Push(door, leader), Throws.Nothing);
            Assert.That(door.Place, Is.EqualTo(Vector3.Zero));
        }
    }
}
