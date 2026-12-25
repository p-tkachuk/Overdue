using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>What turns without an end, such as a wheel or a fan.</summary>
    public sealed class TurningBodyTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [TestCase("1", 0f, 10f, 0f)]
        [TestCase("3", 0f, -10f, 0f)]
        [TestCase("5", 0f, 0f, 10f)]
        [TestCase("7", 0f, 0f, -10f)]
        [TestCase("9", 10f, 0f, 0f)]
        [TestCase("11", -10f, 0f, 0f)]
        public void OneThatIsOnTurnsAtItsSpeed(string flags, float pitch, float yaw, float roll)
        {
            Entity wheel = level.AddPlatform("func_rotating", "spawnflags", flags);
            level.Pass(1);
            Vector3 angles = wheel.Angles;

            level.Pass(5);

            AssertNear(wheel.Angles - angles, 5f * new Vector3(pitch, yaw, roll));
        }

        [Test]
        public void ItsSpeedIsInDegreesASecond()
        {
            Entity wheel = level.AddPlatform("func_rotating", "spawnflags", "1", "speed", "35");
            level.Pass(1);
            float yaw = wheel.Angles.Y;

            level.Pass(10);

            Assert.That(wheel.Angles.Y - yaw, Is.EqualTo(35f).Within(NEARLY));
        }

        [Test]
        public void AUseTurnsItOnAndOff()
        {
            Entity wheel = level.AddPlatform("func_rotating", "targetname", "fan");
            level.Pass(5);
            Assert.That(wheel.Angles, Is.EqualTo(Vector3.Zero));
            Assert.That(wheel.Mover.IsOn, Is.False);

            level.Run.UseNamed("fan");
            level.Pass(5);
            Assert.That(wheel.Angles.Y, Is.InRange(39f, 51f));
            Assert.That(wheel.Mover.IsOn, Is.True);

            level.Run.UseNamed("fan");
            level.Pass(1);
            Vector3 angles = wheel.Angles;
            level.Pass(5);
            AssertNear(wheel.Angles, angles);
        }

        // It is drawn on the straight way between two ticks: a whole turn in between would be seen.
        [Test]
        public void ItTurnsSmoothlyEvenAfterHours()
        {
            Entity wheel = level.AddPlatform("func_rotating", "spawnflags", "1", "speed", "400");
            level.Pass(1);
            float first = wheel.Angles.Y;
            level.Pass(300_000);

            for (int tick = 0; tick < 100; tick++)
            {
                level.Pass(1);
                Assert.That(wheel.Angles.Y - wheel.AnglesBefore.Y, Is.EqualTo(40f).Within(0.05f));
            }

            // 300,100 times 40 degrees are 33,344 turns and 160 degrees.
            float turned = wheel.Angles.Y - first;
            Assert.That(turned - MathF.Floor(turned / 360f) * 360f, Is.EqualTo(160f).Within(0.5f));
        }
    }
}
