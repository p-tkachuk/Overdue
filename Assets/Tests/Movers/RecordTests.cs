using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>
    /// The level's record holds all: whoever takes it up in the middle goes on as if nothing had been.
    /// </summary>
    public sealed class RecordTests
    {
        private const int WHOLE = 80;

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(9)]
        [TestCase(15)]
        [TestCase(22)]
        public void ADoorGoesOnWhereItWas(int ticks) => AssertGoesOn(ticks, level =>
        {
            Entity door = level.AddDoor(
                "wait", "1", "target", "way", "noise", "begin.wav;go.wav;end.wav", "noise2", "back.wav");
            level.Add("func_areaportal", "targetname", "way", "style", "3");
            level.Use(door);
            return door;
        });

        [TestCase(3)]
        [TestCase(12)]
        [TestCase(20)]
        public void ATurningDoorTurnsToTheSideItHasChosen(int ticks) => AssertGoesOn(ticks, level =>
        {
            Entity door = level.AddBody(
                "func_door_rotating", Vector3.Zero, new Vector3(62f, 8f, 98f), "spawnflags", "256", "wait", "1");
            Entity leader = level.AddLeader(new Vector3(-200f, 0f, 0f), 90f);
            level.Use(door);
            level.PassUntil(() => door.Angles != Vector3.Zero);
            leader.PutAt(leader.Place, new Vector3(0f, 270f, 0f));
            return door;
        });

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(12)]
        [TestCase(18)]
        [TestCase(25)]
        public void ATrainGoesOnToTheSameCorner(int ticks) => AssertGoesOn(ticks, level =>
        {
            Entity first = level.AddCorner("one", Vector3.Zero, "target", "two", "sequence", "5:10");
            level.AddCorner("two", new Vector3(100f, 0f, 0f), "target", "one", "wait", "1", "sequence", "5:20");
            return level.AddTrain(first, "noise", "begin.wav;go.wav;end.wav", "spawnflags", "3", "targetname", "tram");
        });

        [TestCase("1")]
        [TestCase("3")]
        public void AWheelKeepsTurning(string flags) => AssertGoesOn(
            10, level => level.AddPlatform("func_rotating", "spawnflags", flags, "targetname", "wheel"));

        // A door that was used and has not moved yet moves all the same.
        [Test]
        public void AUseIsNotLost()
        {
            var level = new MoverLevel();
            Entity door = level.AddDoor("wait", "-1");
            level.Use(door);

            level.EnterAgain();
            level.Pass(10);

            AssertNear(door.Place, new Vector3(56f, 0f, 0f));
        }

        [Test]
        public void PassagesStayAsTheRecordHasThemWhenALevelIsTakenUp()
        {
            var level = new MoverLevel();
            Entity door = level.AddDoor("wait", "-1", "target", "way");
            level.Add("func_areaportal", "targetname", "way", "style", "3");
            level.Add("func_areaportal", "targetname", "other", "style", "4");
            level.Use(door);
            level.Pass(20);

            // Somebody has shut the one behind the open door, and opened the other.
            level.Run.UseNamed("way");
            level.Run.UseNamed("other");
            level.EnterAgain();

            Assert.That(door.Mover.Stage, Is.EqualTo(Stage.Away));
            Assert.That(level.Level.OpenPassages, Is.EquivalentTo(new[] { 4 }));
        }

        // One goes through, the other is taken up again after so many ticks. Both have to do the same from then on.
        private static void AssertGoesOn(int ticks, Func<MoverLevel, Entity> make)
        {
            var whole = new MoverLevel();
            var cut = new MoverLevel();
            Entity first = make(whole);
            Entity second = make(cut);
            whole.Pass(ticks);
            cut.Pass(ticks);
            cut.EnterAgain();
            for (int tick = ticks; tick < WHOLE; tick++)
            {
                AssertNear(second.Place, first.Place);
                AssertNear(second.Angles, first.Angles);
                Assert.That(second.Hum, Is.EqualTo(first.Hum));
                Assert.That(cut.Level.OpenPassages, Is.EquivalentTo(whole.Level.OpenPassages));
                whole.Pass(1);
                cut.Pass(1);
            }

            Assert.That(cut.Machine.Heard, Has.Count.EqualTo(whole.Machine.Heard.Count));
            Assert.That(cut.Requests.Asked, Is.EqualTo(whole.Requests.Asked));
        }
    }
}
