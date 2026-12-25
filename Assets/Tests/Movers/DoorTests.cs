using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>One door that slides: its way, its times, and what a use does.</summary>
    public sealed class DoorTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        // The box of the door is 64 long, 10 wide and 100 high.
        [TestCase("0", 56f, 0f, 0f)]
        [TestCase("180", -56f, 0f, 0f)]
        [TestCase("90", 0f, 2f, 0f)]
        [TestCase("-1", 0f, 0f, 92f)]
        [TestCase("-2", 0f, 0f, -92f)]
        public void ItSlidesAsFarAsItIsLongLessItsLip(string angle, float x, float y, float z)
        {
            Entity door = level.AddDoor("angle", angle);

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Place, new Vector3(x, y, z));
        }

        [Test]
        public void ASlantingDoorIsAsLongAsItsBoxBetweenTwoPlanes()
        {
            Entity door = level.AddDoor("angle", "45");

            level.Use(door);
            level.Pass(20);

            // 64 + 10 units, each times the cosine of 45 degrees.
            Assert.That(door.Place.Length(), Is.EqualTo(74f * 0.70711f - 8f).Within(0.3f));
        }

        [TestCase("4", 60f)]
        [TestCase("0", 56f)]
        [TestCase("-100", 164f)]
        [TestCase("80", -16f)]
        public void TheLipIsLeftOut(string lip, float way)
        {
            Entity door = level.AddDoor("lip", lip);

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Place, new Vector3(way, 0f, 0f));
        }

        [Test]
        public void ItGoesFromItsOrigin()
        {
            Entity door = level.AddDoor("origin", "1000 20 5");

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Place, new Vector3(1056f, 20f, 5f));
        }

        [TestCase("100", 6)]
        [TestCase("0", 6)]
        [TestCase("20", 28)]
        [TestCase("2000", 1)]
        public void ItsSpeedSaysHowLongItTakes(string speed, int ticks)
        {
            Entity door = level.AddDoor("speed", speed);

            level.Use(door);

            AssertTook(level.PassUntil(() => door.Place.X > 55.99f), ticks);
        }

        [Test]
        public void ItGoesTheSameWayInEveryTickAndTheRestInTheLast()
        {
            Entity door = level.AddDoor();
            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);

            Assert.That(door.Place.X, Is.EqualTo(10f).Within(NEARLY));
            level.Pass(4);
            Assert.That(door.Place.X, Is.EqualTo(50f).Within(NEARLY));
            level.Pass(1);
            Assert.That(door.Place.X, Is.EqualTo(56f).Within(NEARLY));
        }

        [Test]
        public void ItIsDrawnBetweenWhereItWasAndWhereItIs()
        {
            Entity door = level.AddDoor();
            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            level.Pass(1);

            Assert.That(door.PlaceBefore.X, Is.EqualTo(10f).Within(NEARLY));
            Assert.That(door.Place.X, Is.EqualTo(20f).Within(NEARLY));
        }

        [Test]
        public void NothingMovesUntilItIsUsed()
        {
            Entity door = level.AddDoor("targetname", "gate");

            level.Pass(50);

            Assert.That(door.Place, Is.EqualTo(Vector3.Zero));
            Assert.That(level.Machine.Heard, Is.Empty);
            Assert.That(door.Driver, Is.EqualTo(Driver.Mover));
        }

        [TestCase(null, 30)]
        [TestCase("0", 30)]
        [TestCase("1", 10)]
        [TestCase("7.5", 75)]
        public void ItStaysOpenForItsWaitAndShuts(string wait, int ticks)
        {
            Entity door = wait == null ? level.AddDoor() : level.AddDoor("wait", wait);
            level.Use(door);
            level.PassUntil(() => door.Place.X > 55.99f);

            AssertTook(level.PassUntil(() => door.Place.X < 55.99f), ticks);
            level.Pass(5);
            AssertNear(door.Place, Vector3.Zero);
        }

        [Test]
        public void OneThatDoesNotWaitStaysOpen()
        {
            Entity door = level.AddDoor("wait", "-1");
            level.Use(door);
            level.Pass(500);

            AssertNear(door.Place, new Vector3(56f, 0f, 0f));
        }

        [Test]
        public void AUseWhileItIsOpenBeginsItsWaitingAnew()
        {
            Entity door = level.AddDoor("wait", "2");
            level.Use(door);
            level.PassUntil(() => door.Place.X > 55.99f);
            level.Pass(15);

            level.Use(door);

            AssertTook(level.PassUntil(() => door.Place.X < 55.99f), 20);
        }

        [Test]
        public void AUseWhileItOpensDoesNothing()
        {
            Entity door = level.AddDoor("speed", "20");
            level.Use(door);
            level.PassUntil(() => door.Place.X > 20f);

            level.Use(door);

            AssertTook(level.PassUntil(() => door.Place.X > 55.99f), 17);
        }

        [Test]
        public void AUseWhileItShutsOpensItAgain()
        {
            Entity door = level.AddDoor("speed", "20", "wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Place.X > 55.99f);
            level.PassUntil(() => door.Place.X < 40f);

            level.Use(door);

            Assert.That(level.PassUntil(() => door.Place.X > 55.99f), Is.InRange(8, 12));
        }

        [Test]
        public void OneThatIsTurnedOverStaysAndShutsWithTheNextUse()
        {
            Entity door = level.AddDoor("spawnflags", "32", "wait", "1");
            level.Use(door);
            level.Pass(100);
            AssertNear(door.Place, new Vector3(56f, 0f, 0f));

            level.Use(door);

            AssertTook(level.PassUntil(() => door.Place.X < NEARLY), 6);
        }

        [Test]
        public void OneThatIsTurnedOverGoesBackWhenItIsUsedOnItsWay()
        {
            Entity door = level.AddDoor("spawnflags", "32", "speed", "20");
            level.Use(door);
            level.PassUntil(() => door.Place.X > 20f);

            level.Use(door);

            Assert.That(level.PassUntil(() => door.Place.X < NEARLY), Is.InRange(9, 14));
        }

        // Levels has put it to the other end already.
        [Test]
        public void OneThatBeginsOpenShutsAndOpensAgain()
        {
            Entity door = level.AddDoor("spawnflags", "1", "wait", "1");
            door.PutAt(new Vector3(56f, 0f, 0f), Vector3.Zero);

            level.Use(door);

            level.PassUntil(() => door.Place.X < NEARLY);
            AssertTook(level.PassUntil(() => door.Place.X > 55.99f), 16);
        }

        [Test]
        public void ItsRecordSaysWhatItDoes()
        {
            Entity door = level.AddDoor("wait", "2");
            Entity open = level.AddDoor("spawnflags", "1");
            open.PutAt(new Vector3(56f, 0f, 0f), Vector3.Zero);
            level.Pass(1);
            Assert.That(door.Mover.Stage, Is.EqualTo(Stage.Home));
            Assert.That(open.Mover.Stage, Is.EqualTo(Stage.Home));

            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            Assert.That(door.Mover.Stage, Is.EqualTo(Stage.Leaving));

            level.PassUntil(() => door.Mover.Stage == Stage.Away);
            Assert.That(door.Place.X, Is.EqualTo(56f).Within(NEARLY));
            Assert.That(door.Mover.Due - level.Level.Ticks, Is.InRange(19, 21));

            level.PassUntil(() => door.Place.X < 55.99f);
            Assert.That(door.Mover.Stage, Is.EqualTo(Stage.Returning));
        }

        [Test]
        public void SomebodyElseCanHaveIt()
        {
            Entity door = level.AddDoor("wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Place.X > 55.99f);
            door.Take(Driver.Scene);
            level.Pass(100);
            AssertNear(door.Place, new Vector3(56f, 0f, 0f));

            door.LetGo(Driver.Scene);

            Assert.That(level.PassUntil(() => door.Place.X < NEARLY), Is.InRange(5, 9));
        }
    }
}
