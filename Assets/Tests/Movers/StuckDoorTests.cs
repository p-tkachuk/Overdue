using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>A door that goes nowhere, and our mend of it.</summary>
    public sealed class StuckDoorTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        // The box of the door is 64 long and 100 high.
        [TestCase("64")]
        [TestCase("66")]
        public void ItGoesUpWhenThePlayerWantsIt(string lip)
        {
            level.Choices.MendsBlockedWays = true;
            Entity door = level.AddDoor("lip", lip, "sequence", "9999:9999", "wait", "-1");

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Place, new Vector3(0f, 0f, 100f - float.Parse(lip)));
        }

        [Test]
        public void ItStaysWhereItIsWhenThePlayerDoesNot()
        {
            Entity door = level.AddDoor("lip", "64", "sequence", "9999:9999", "noise", "begin.wav");

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Place, Vector3.Zero);
            Assert.That(level.Machine.Heard, Has.Count.GreaterThan(0));
        }

        [TestCase("lip", "60", 4f)]
        [TestCase("lip", "80", -16f)]
        public void OthersDoWhatTheMapSays(string key, string value, float way)
        {
            level.Choices.MendsBlockedWays = true;
            Entity door = way > 0f
                ? level.AddDoor(key, value, "sequence", "9999:9999", "wait", "-1")
                : level.AddDoor(key, value, "targetname", "bridge", "wait", "-1");

            level.Use(door);
            level.Pass(20);

            AssertNear(door.Place, new Vector3(way, 0f, 0f));
        }
    }
}
