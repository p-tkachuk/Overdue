using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class FirstPlaceTests
    {
        private const float NEARLY = 0.01f;

        private static readonly Vector3 LOWEST = new Vector3(100f, 200f, 0f);
        private static readonly Vector3 HIGHEST = new Vector3(162f, 208f, 98f);

        // With its two units more the door's box is 64 long, 10 wide and 100 high.
        [TestCase("0", 56f, 0f, 0f)]
        [TestCase("180", -56f, 0f, 0f)]
        [TestCase("90", 0f, 2f, 0f)]
        [TestCase("270", 0f, -2f, 0f)]
        [TestCase("-1", 0f, 0f, 92f)]
        [TestCase("-2", 0f, 0f, -92f)]
        [TestCase("45", 31.3431f, 31.3431f, 0f)]
        public void ADoorBeginsOpenAsFarAsItIsLong(string angle, float x, float y, float z) =>
            AssertNear(EnterDoor("spawnflags", "1", "angle", angle).Place, new Vector3(x, y, z));

        [TestCase("24", 40f)]
        [TestCase("-16", 80f)]
        [TestCase("0", 56f)]
        public void ItsLipTakesFromTheWay(string lip, float way) =>
            AssertNear(EnterDoor("spawnflags", "33", "angle", "0", "lip", lip).Place, new Vector3(way, 0f, 0f));

        [Test]
        public void AnOpenDoorBeganAtItsOrigin() =>
            AssertNear(
                EnterDoor("spawnflags", "1", "angle", "0", "origin", "5 6 7").Place, new Vector3(61f, 6f, 7f));

        [Test]
        public void ADoorThatIsShutHasNotMoved()
        {
            Assert.That(EnterDoor("angle", "90").Place, Is.EqualTo(Vector3.Zero));
            Assert.That(EnterDoor("angle", "90", "spawnflags", "32").Place, Is.EqualTo(Vector3.Zero));
        }

        [TestCase("1", 0f, 65f, 0f)]
        [TestCase("35", 0f, -65f, 0f)]
        [TestCase("97", 0f, 0f, 65f)]
        [TestCase("99", 0f, 0f, -65f)]
        [TestCase("129", 65f, 0f, 0f)]
        [TestCase("32", 0f, 0f, 0f)]
        public void ATurningDoorBeginsTurned(string flags, float pitch, float yaw, float roll)
        {
            Entity door = Find(new WrittenMap().WithBody(LOWEST, HIGHEST).With(
                "classname", "func_door_rotating", "model", "*2", "origin", "5 6 7",
                "spawnflags", flags, "distance", "65"));

            AssertNear(door.Angles, new Vector3(pitch, yaw, roll));
            Assert.That(door.Place, Is.EqualTo(new Vector3(5f, 6f, 7f)));
        }

        [Test]
        public void ATurningDoorCanWriteATurnBelowZero() =>
            AssertNear(
                Find(new WrittenMap().WithBody(LOWEST, HIGHEST).With(
                    "classname", "func_door_rotating", "model", "*2", "spawnflags", "161", "distance", "-90")).Angles,
                new Vector3(-90f, 0f, 0f));

        [Test]
        public void ATrainBeginsAtItsFirstCorner()
        {
            Entity train = Find(new WrittenMap().WithBody(LOWEST, HIGHEST)
                .With("classname", "func_train", "model", "*2", "target", "stop2")
                .With("classname", "path_corner", "targetname", "stop1", "origin", "1 1 1")
                .With("classname", "path_corner", "targetname", "stop2", "origin", "500 600 -40"));

            AssertNear(train.Place + train.Lowest, new Vector3(500f, 600f, -40f));
            Assert.That(train.PlaceBefore, Is.EqualTo(train.Place));
        }

        [Test]
        public void ATrainWithoutAWayStaysAtItsOrigin() =>
            Assert.That(
                Find(new WrittenMap().WithBody(LOWEST, HIGHEST)
                    .With("classname", "func_train", "model", "*2", "origin", "5 6 7")
                    .With("classname", "path_corner", "origin", "1 1 1")).Place,
                Is.EqualTo(new Vector3(5f, 6f, 7f)));

        [Test]
        public void ALiftBeginsDown() =>
            Assert.That(EnterLift().Find(2).Place, Is.EqualTo(new Vector3(0f, 0f, -90f)));

        // The box of the body reaches 1 beyond what it is made of, and so it is 18 high.
        [TestCase(null, -10f)]
        [TestCase("3", -15f)]
        public void ALiftWithoutAHeightBeginsDownByItsOwnLessALip(string lip, float down)
        {
            WrittenMap map = new WrittenMap().WithBody(Vector3.Zero, new Vector3(200f, 150f, 16f));
            map = lip == null ? map.With("classname", "func_plat", "model", "*2")
                : map.With("classname", "func_plat", "model", "*2", "lip", lip);

            Assert.That(Enter(map).Find(2).Place, Is.EqualTo(new Vector3(0f, 0f, down)));
        }

        [Test]
        public void TheZoneOfALiftReachesFromBelowToAbove()
        {
            Entity zone = EnterLift().Find(3);

            Assert.That(zone.Stops, Is.EqualTo(Stops.Zone));
            Assert.That(zone.Place, Is.EqualTo(Vector3.Zero));
            Assert.That(zone.Lowest, Is.EqualTo(new Vector3(24f, 24f, -73f)));
            Assert.That(zone.Highest, Is.EqualTo(new Vector3(176f, 126f, 25f)));
        }

        [TestCase("classname", "func_wall", "model", "*99")]
        [TestCase("classname", "func_wall", "model", "*x")]
        [TestCase("classname", "func_wall")]
        [TestCase("classname", "func_door", "spawnflags", "1", "angle", "0")]
        [TestCase("classname", "func_plat", "height", "90")]
        [TestCase("classname", "func_plat", "model", "*2")]
        [TestCase("classname", "func_train", "model", "*2", "target", "nowhere")]
        [TestCase("classname", "func_door", "model", "*2", "spawnflags", "yes", "lip", "much")]
        [TestCase("classname", "light", "targetname", "stairs", "style", "dark")]
        [TestCase("classname", "clerk", "origin", "far away")]
        public void ABrokenThingDoesNotStopTheLevel(params string[] words) =>
            Assert.That(Enter(new WrittenMap().WithBody(LOWEST, HIGHEST).With(words)), Is.Not.Null);

        private static Level EnterLift() =>
            Enter(new WrittenMap().WithBody(Vector3.Zero, new Vector3(200f, 150f, 16f))
                .With("classname", "func_plat", "model", "*2", "height", "90"));

        private static Entity EnterDoor(params string[] words)
        {
            var all = new string[words.Length + 4];
            new[] { "classname", "func_door", "model", "*2" }.CopyTo(all, 0);
            words.CopyTo(all, 4);
            return Find(new WrittenMap().WithBody(LOWEST, HIGHEST).With(all));
        }

        private static Entity Find(WrittenMap map) => Enter(map).Find(2);

        private static Level Enter(WrittenMap map) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, new Arrival());

        private static void AssertNear(Vector3 actual, Vector3 expected) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(NEARLY), $"{actual} is not {expected}");
    }
}
