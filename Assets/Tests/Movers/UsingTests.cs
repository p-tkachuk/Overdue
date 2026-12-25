using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>What a use reaches: names, what a door sets off, passages, walls and what turns.</summary>
    public sealed class UsingTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void AllOfOneNameAreUsedInAnyCase()
        {
            Entity first = level.AddDoor("targetname", "Gate");
            Entity second = level.AddDoor("targetname", "gate");
            Entity other = level.AddDoor("targetname", "gates");

            level.Run.UseNamed("GATE");
            level.Pass(10);

            AssertNear(first.Place, new Vector3(56f, 0f, 0f));
            AssertNear(second.Place, new Vector3(56f, 0f, 0f));
            AssertNear(other.Place, Vector3.Zero);
        }

        [TestCase("nobody")]
        [TestCase("")]
        [TestCase(null)]
        public void ANameThatNobodyHasDoesNothing(string name)
        {
            Entity door = level.AddDoor("targetname", "gate");
            Entity nameless = level.AddDoor();

            level.Run.UseNamed(name);
            level.Pass(10);

            AssertNear(door.Place, Vector3.Zero);
            AssertNear(nameless.Place, Vector3.Zero);
        }

        [Test]
        public void ADoorUsesItsTargetWhenItOpensAndNotWhenItShuts()
        {
            Entity door = level.AddDoor("target", "flap", "wait", "1");
            Entity flap = level.AddDoor("targetname", "Flap", "spawnflags", "32");

            level.Use(door);
            level.Pass(100);

            AssertNear(door.Place, Vector3.Zero);
            AssertNear(flap.Place, new Vector3(56f, 0f, 0f));
        }

        [Test]
        public void ItUsesItsTargetAgainWhenItTurnsRoundToOpen()
        {
            Entity door = level.AddDoor("target", "flap", "wait", "1", "speed", "20");
            Entity flap = level.AddDoor("targetname", "flap", "spawnflags", "32");
            level.Use(door);
            level.PassUntil(() => door.Place.X > 55.99f);
            level.PassUntil(() => door.Place.X < 40f);

            level.Use(door);
            level.Pass(20);

            AssertNear(flap.Place, Vector3.Zero);
        }

        [Test]
        public void ItsPassageIsOpenUntilItIsShut()
        {
            Entity door = level.AddDoor("target", "way", "wait", "1");
            level.Add("func_areaportal", "targetname", "WAY", "style", "3");
            level.Add("func_areaportal", "targetname", "other", "style", "4");
            level.Pass(1);
            Assert.That(level.Level.OpenPassages, Is.Empty);

            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            Assert.That(level.Level.OpenPassages, Is.EquivalentTo(new[] { 3 }));

            level.PassUntil(() => door.Mover.Stage == Stage.Returning);
            level.Pass(3);
            Assert.That(level.Level.OpenPassages, Is.EquivalentTo(new[] { 3 }));

            level.PassUntil(() => door.Mover.Stage == Stage.Home);
            Assert.That(level.Level.OpenPassages, Is.Empty);
        }

        // Its home is where it is open, so its passage stands open there too, when Levels has made the level.
        [Test]
        public void ThePassageOfOneThatBeginsOpenIsOpenedWhenItLeavesItsHome()
        {
            Entity door = level.AddDoor("target", "way", "spawnflags", "33");
            level.Add("func_areaportal", "targetname", "way", "style", "3");
            door.PutAt(new Vector3(56f, 0f, 0f), Vector3.Zero);

            level.Use(door);
            level.Pass(10);
            Assert.That(level.Level.OpenPassages, Is.EquivalentTo(new[] { 3 }));

            level.Use(door);
            level.Pass(10);
            Assert.That(level.Level.OpenPassages, Is.Empty);
        }

        [Test]
        public void APassageThatIsUsedItselfIsTurnedOver()
        {
            level.Add("func_areaportal", "targetname", "way", "style", "3");

            level.Run.UseNamed("way");
            Assert.That(level.Level.OpenPassages, Is.EquivalentTo(new[] { 3 }));

            level.Run.UseNamed("way");
            Assert.That(level.Level.OpenPassages, Is.Empty);
        }

        [TestCase("0")]
        [TestCase("1")]
        public void AWallVanishesOnce(string flags)
        {
            Entity wall = AddWall("spawnflags", flags, "targetname", "wall");
            wall.Look.IsHidden = flags == "1";

            level.Run.UseNamed("wall");
            Assert.That(wall.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(wall.Look.IsHidden, Is.True);

            level.Run.UseNamed("wall");
            Assert.That(wall.Stops, Is.EqualTo(Stops.Nothing));
        }

        [TestCase("2")]
        [TestCase("4")]
        public void SomeWallsComeBack(string flags)
        {
            Entity wall = AddWall("spawnflags", flags);
            level.Use(wall);

            level.Use(wall);

            Assert.That(wall.Stops, Is.EqualTo(Stops.Body));
            Assert.That(wall.Look.IsHidden, Is.False);
        }

        // Such a wall is seen from the beginning, and nobody runs into it before it is used.
        [Test]
        public void AThingThatCannotBeUsedDoesNothing()
        {
            Entity lamp = level.Add("path_corner", "targetname", "here");

            level.Use(lamp);
            level.Run.UseNamed("here");
            level.Pass(5);

            Assert.That(level.Machine.Heard, Is.Empty);
            Assert.That(level.Requests.Asked, Is.Empty);
        }

        private Entity AddWall(params string[] words) =>
            level.AddBody("func_wall", Vector3.Zero, new Vector3(64f, 8f, 64f), words);
    }
}
