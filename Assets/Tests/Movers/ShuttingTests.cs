using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>Doors that somebody stands in: whether they shut.</summary>
    public sealed class ShuttingTests
    {
        // In the middle of where the door of these tests is shut, and beside it.
        private static readonly Vector3 IN_THE_WAY = new Vector3(130f, 204f, 0f);
        private static readonly Vector3 BESIDE = new Vector3(130f, 300f, 0f);

        private MoverLevel level;

        [SetUp]
        public void SetUp()
        {
            level = new MoverLevel();
            level.AddFloor(0f);
        }

        [Test]
        public void ADoorDoesNotShutOnTheLeader()
        {
            Entity door = AddOpenDoor();
            Entity leader = level.AddLeader(IN_THE_WAY);
            level.Pass(100);
            AssertNear(door.Place, new Vector3(0f, 0f, 92f));

            leader.PutAt(BESIDE, Vector3.Zero);

            // It looks every half second.
            Assert.That(level.PassUntil(() => door.Place.Z < 91.99f), Is.InRange(1, 7));
            level.Pass(10);
            AssertNear(door.Place, Vector3.Zero);
        }

        [Test]
        public void NorOnSomebodyElseWhoWalks()
        {
            Entity door = AddOpenDoor();
            level.AddWalker(IN_THE_WAY);

            level.Pass(100);

            AssertNear(door.Place, new Vector3(0f, 0f, 92f));
        }

        [Test]
        public void TouchingItsPlaceIsEnough()
        {
            Entity door = AddOpenDoor();

            // The door's box ends at 209, and his reaches 16 units to every side.
            level.AddLeader(new Vector3(130f, 225f, 0f));

            level.Pass(100);

            AssertNear(door.Place, new Vector3(0f, 0f, 92f));
        }

        [Test]
        public void AThingInItsWayDoesNotMatter()
        {
            Entity door = AddOpenDoor();
            Entity crate = level.Add("crate");
            crate.Lowest = new Vector3(-16f, -16f, 0f);
            crate.Highest = new Vector3(16f, 16f, 32f);
            crate.Stops = Stops.Box;
            crate.PutAt(IN_THE_WAY, Vector3.Zero);

            level.Pass(100);

            AssertNear(door.Place, Vector3.Zero);
        }

        [Test]
        public void ThePlaceThatCountsIsWhereItIsShutAndNotWhereItIs()
        {
            Entity door = level.AddDoor("wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Away);

            // The door is at 156 to 218 now, and was at 100 to 162.
            level.AddLeader(new Vector3(190f, 216f, 0f));
            level.Pass(40);

            AssertNear(door.Place, Vector3.Zero);
        }

        [Test]
        public void AUseShutsNobodyInEither()
        {
            Entity door = level.AddDoor("angle", "-1", "spawnflags", "32");
            level.Use(door);
            level.Pass(20);
            Entity leader = level.AddLeader(IN_THE_WAY);

            level.Use(door);
            level.Pass(50);
            AssertNear(door.Place, new Vector3(0f, 0f, 92f));

            leader.PutAt(BESIDE, Vector3.Zero);
            level.Pass(20);
            AssertNear(door.Place, Vector3.Zero);
        }

        // It is turned by 90 degrees: the largest number of its box is 63, and the cube goes 64 to every side.
        [TestCase(560f, 60f, true)]
        [TestCase(440f, -60f, true)]
        [TestCase(585f, 0f, false)]
        [TestCase(500f, 85f, false)]
        public void OneThatTurnsLooksAllAround(float x, float y, bool staysOpen)
        {
            Entity door = level.AddBody(
                "func_door_rotating", new Vector3(0f, -4f, 0f), new Vector3(62f, 4f, 50f),
                "wait", "1", "origin", "500 0 0");
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Away);
            level.AddLeader(new Vector3(x, y, 0f));

            level.Pass(50);

            AssertNear(door.Angles, staysOpen ? new Vector3(0f, 90f, 0f) : Vector3.Zero);
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        public void ADoorWithThreeOthersAroundItLooksForNobody(int others, bool shuts)
        {
            for (int index = 0; index < others; index++)
            {
                float height = 30f * index;
                level.AddBody(
                    "func_wall", new Vector3(163f, 200f, height), new Vector3(180f, 208f, height + 20f));
            }

            Entity door = AddOpenDoor();
            level.AddLeader(IN_THE_WAY);
            level.Pass(100);

            AssertNear(door.Place, shuts ? Vector3.Zero : new Vector3(0f, 0f, 92f));
        }

        // A door that goes up by 92, and is open now, with a second to go until it shuts.
        private Entity AddOpenDoor()
        {
            Entity door = level.AddDoor("angle", "-1", "wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Away);
            return door;
        }
    }
}
