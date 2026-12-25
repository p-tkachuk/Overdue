using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>Doors that belong together.</summary>
    public sealed class TeamTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [TestCase(0)]
        [TestCase(1)]
        public void WhoeverIsUsedAllMove(int used)
        {
            Entity[] doors = { level.AddDoor("team", "gate"), level.AddDoor("team", "gate", "angle", "180") };

            level.Use(doors[used]);
            level.Pass(10);

            AssertNear(doors[0].Place, new Vector3(56f, 0f, 0f));
            AssertNear(doors[1].Place, new Vector3(-56f, 0f, 0f));
        }

        [Test]
        public void ATeamIsWrittenLetterByLetter()
        {
            Entity first = level.AddDoor("team", "gate");
            Entity second = level.AddDoor("team", "Gate");

            level.Use(first);
            level.Pass(10);

            AssertNear(first.Place, new Vector3(56f, 0f, 0f));
            AssertNear(second.Place, Vector3.Zero);
        }

        // 28 units at the speed of the first, 20 units a second, are 14 ticks.
        [Test]
        public void AllTakeAsLongAsTheShortestWayAtTheSpeedOfTheFirst()
        {
            Entity first = level.AddDoor("team", "gate", "speed", "20");
            Entity second = level.AddDoor("team", "gate", "speed", "100", "lip", "36");

            level.Use(first);
            level.PassUntil(() => first.Place.X > 0f);
            level.Pass(6);
            Assert.That(first.Place.X, Is.EqualTo(28f).Within(NEARLY));
            Assert.That(second.Place.X, Is.EqualTo(14f).Within(NEARLY));

            level.Pass(7);
            AssertNear(first.Place, new Vector3(56f, 0f, 0f));
            AssertNear(second.Place, new Vector3(28f, 0f, 0f));
        }

        [Test]
        public void ATurningDoorAndASlidingOneTakeTheSameTime()
        {
            Entity sliding = level.AddDoor("team", "gate", "speed", "40");
            Entity turning = level.AddBody(
                "func_door_rotating", Vector3.Zero, new Vector3(62f, 8f, 98f),
                "team", "gate", "distance", "112", "origin", "900 0 0");

            level.Use(turning);
            level.PassUntil(() => sliding.Place.X > 0f);
            level.Pass(6);

            Assert.That(sliding.Place.X, Is.EqualTo(28f).Within(NEARLY));
            Assert.That(turning.Angles.Y, Is.EqualTo(56f).Within(0.05f));
        }

        // Each use turns it over: two of them would leave it shut.
        [Test]
        public void ANameThatAllHaveUsesTheTeamOnce()
        {
            Entity first = level.AddDoor("team", "gate", "targetname", "both", "spawnflags", "32");
            Entity second = level.AddDoor("team", "gate", "targetname", "both", "spawnflags", "32");

            level.Run.UseNamed("both");
            level.Pass(10);

            AssertNear(first.Place, new Vector3(56f, 0f, 0f));
            AssertNear(second.Place, new Vector3(56f, 0f, 0f));
        }

        // The leader stands in the space of the first, so that only the second has shut.
        [Test]
        public void OneThatHasShutOpensAgainWhileTheFirstIsStillOpen()
        {
            Entity first = level.AddDoor("team", "gate", "wait", "1");
            Entity second = level.AddDoor("team", "gate", "wait", "1", "origin", "0 900 0");
            level.Use(first);
            level.PassUntil(() => first.Mover.Stage == Stage.Away);
            level.AddLeader(new Vector3(130f, 204f, 0f));
            level.PassUntil(() => second.Mover.Stage == Stage.Home);
            Assert.That(first.Mover.Stage, Is.EqualTo(Stage.Away));

            level.Use(second);
            level.Pass(8);

            AssertNear(first.Place, new Vector3(56f, 0f, 0f));
            AssertNear(second.Place, new Vector3(56f, 900f, 0f));
        }

        [Test]
        public void EachUsesItsTargetAndOpensItsPassage()
        {
            Entity first = level.AddDoor("team", "gate");
            level.AddDoor("team", "gate", "target", "way");
            level.Add("func_areaportal", "targetname", "way", "style", "7");

            level.Use(first);
            level.PassUntil(() => first.Place.X > 0f);
            Assert.That(level.Level.OpenPassages, Is.EquivalentTo(new[] { 7 }));

            level.PassUntil(() => first.Mover.Stage == Stage.Home);
            Assert.That(level.Level.OpenPassages, Is.Empty);
        }

        [Test]
        public void TheWorldIsInNoTeam()
        {
            var words = new System.Collections.Generic.Dictionary<string, string>
            {
                ["classname"] = "worldspawn", ["team"] = "gate",
            };
            var other = new Level(level.Level.Map);
            other.Space = new MoverSpace(other);
            other.Add(words);
            Entity door = other.Add(level.AddDoor("team", "gate").Words);
            door.Look.Body = 1;
            door.Lowest = new Vector3(99f, 199f, -1f);
            door.Highest = new Vector3(163f, 209f, 99f);
            door.Stops = Stops.Body;
            Overdue.Movers.IMoversRun run =
                MoversUnderTest.Create(level.Requests, level.Machine, level.Choices).Enter(other);

            run.Use(door, null);
            for (int tick = 0; tick < 10; tick++)
            {
                other.Ticks++;
                run.Tick(door);
            }

            AssertNear(door.Place, new Vector3(56f, 0f, 0f));
        }
    }
}
