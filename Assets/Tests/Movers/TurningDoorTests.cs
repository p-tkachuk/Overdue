using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>One door that turns about its place.</summary>
    public sealed class TurningDoorTests
    {
        private static readonly Vector3 LOWEST = new Vector3(0f, -4f, 0f);
        private static readonly Vector3 HIGHEST = new Vector3(62f, 4f, 98f);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [TestCase("0", 0f, 60f, 0f)]
        [TestCase("2", 0f, -60f, 0f)]
        [TestCase("64", 0f, 0f, 60f)]
        [TestCase("66", 0f, 0f, -60f)]
        [TestCase("128", 60f, 0f, 0f)]
        [TestCase("130", -60f, 0f, 0f)]
        public void ItsFlagsSayAboutWhatItTurns(string flags, float pitch, float yaw, float roll)
        {
            Entity door = AddDoor("spawnflags", flags, "distance", "60");

            level.Use(door);
            level.Pass(10);

            AssertNear(door.Angles, new Vector3(pitch, yaw, roll));
            AssertNear(door.Place, new Vector3(500f, 0f, 0f));
        }

        [TestCase(null)]
        [TestCase("0")]
        public void WithoutADistanceItTurnsAQuarter(string distance)
        {
            Entity door = distance == null ? AddDoor() : AddDoor("distance", distance);

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Angles, new Vector3(0f, 90f, 0f));
        }

        [TestCase("100", 9)]
        [TestCase("30", 30)]
        public void ItsSpeedIsInDegrees(string speed, int ticks)
        {
            Entity door = AddDoor("speed", speed, "distance", "90");

            level.Use(door);

            AssertTook(level.PassUntil(() => door.Angles.Y > 89.99f), ticks);
        }

        [Test]
        public void ItWaitsAndTurnsBack()
        {
            Entity door = AddDoor("wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Angles.Y > 89.99f);

            AssertTook(level.PassUntil(() => door.Angles.Y < 89.99f), 10);
            level.Pass(8);
            AssertNear(door.Angles, Vector3.Zero);
        }

        // Levels has turned it already.
        [Test]
        public void OneThatBeginsOpenShuts()
        {
            Entity door = AddDoor("spawnflags", "35", "distance", "90");
            door.PutAt(door.Place, new Vector3(0f, -90f, 0f));

            level.Use(door);
            level.Pass(12);
            AssertNear(door.Angles, Vector3.Zero);

            level.Use(door);
            level.Pass(12);
            AssertNear(door.Angles, new Vector3(0f, -90f, 0f));
        }

        // The door is south-east of him, or north-east. When he looks east, what is south of him is to his right.
        [TestCase(200f, 0f, -90f)]
        [TestCase(-200f, 0f, 90f)]
        [TestCase(200f, 90f, -90f)]
        [TestCase(200f, 270f, 90f)]
        public void SomeTurnAwayFromTheLeader(float y, float yaw, float expected)
        {
            Entity door = AddDoor("spawnflags", "256");
            level.AddLeader(new Vector3(400f, y, 0f), yaw);

            level.Use(door);
            level.Pass(12);

            AssertNear(door.Angles, new Vector3(0f, expected, 0f));
        }

        [Test]
        public void ItDecidesAnewEachTimeToWhichSide()
        {
            Entity door = AddDoor("spawnflags", "256", "wait", "1");
            Entity leader = level.AddLeader(new Vector3(300f, 0f, 0f), 90f);
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Away);
            Assert.That(door.Angles.Y, Is.EqualTo(-90f).Within(NEARLY));
            Assert.That(door.Mover.AwayAngles.Y, Is.EqualTo(-90f).Within(NEARLY));
            level.PassUntil(() => door.Mover.Stage == Stage.Home);

            leader.PutAt(leader.Place, new Vector3(0f, 270f, 0f));
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Away);

            Assert.That(door.Angles.Y, Is.EqualTo(90f).Within(NEARLY));
        }

        private Entity AddDoor(params string[] words) => level.AddBody(
            "func_door_rotating", LOWEST, HIGHEST, words.Concat(new[] { "origin", "500 0 0" }).ToArray());
    }
}
