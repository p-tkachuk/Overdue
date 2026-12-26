using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>How fast somebody flies, read and written.</summary>
    internal sealed class FlyerInSaveTests : WriteTestBase
    {
        private const int VELOCITY = 1860;

        private static readonly Vector3 FAST = new Vector3(0f, -900f, 30.5f), OTHER = new Vector3(1f, 2f, 3f);

        [TestCase("flyer", true)]
        [TestCase("character", false)]
        [TestCase("scavenger", false)]
        public void OnlyWhoFliesGoesOnAsFastAsHeWent(string name, bool goesOn)
        {
            Entity one = OnlyMade(new WrittenEntity(2, name).Three(VELOCITY, FAST));

            Assert.That((one.Velocity, one.Driver), Is.EqualTo((goesOn ? FAST : Vector3.Zero, Driver.Nobody)));
        }

        // Nobody has him: he has come to the end of a way, and the velocity is that of his last step.
        [TestCase(new[] { Driver.Flight }, true)]
        [TestCase(new[] { Driver.Flight, Driver.Walk }, true)]
        [TestCase(new[] { Driver.Flight, Driver.Scene }, true)]
        [TestCase(new[] { Driver.Walk }, false)]
        [TestCase(new Driver[0], false)]
        public void OnlyAFlightIsWritten(Driver[] drivers, bool isWritten)
        {
            Assert.That(Flown("flyer", OTHER, one => GoOn(one, FAST, drivers)), Is.EqualTo(isWritten ? FAST : Vector3.Zero));
            Assert.That(Flown("character", OTHER, one => GoOn(one, FAST, drivers)), Is.EqualTo(OTHER));
        }

        [Test]
        public void WhoFliesNoMoreHasNoVelocityInTheSave() =>
            Assert.That(Flown("flyer", FAST, one => one.Velocity = Vector3.Zero), Is.EqualTo(Vector3.Zero));

        [Test]
        public void ASaveThatNobodyHasTouchedHasHimFlying() => Assert.That(Flown("flyer", FAST, _ => { }), Is.EqualTo(FAST));

        [Test]
        public void AShotThatWasMadeSinceFliesOn()
        {
            var map = new SavedMap();
            UnpackedSave written = Written(map, new WrittenSave(map), level => GoOn(
                level.Add(new Dictionary<string, string> { ["classname"] = "flyer" }, Parts.Kinds.Find("flyer")), FAST, Driver.Flight));

            Assert.That(written.Entity(2).Three(VELOCITY), Is.EqualTo(FAST));
        }

        private static void GoOn(Entity one, Vector3 velocity, params Driver[] drivers)
        {
            one.Velocity = velocity;
            Array.ForEach(drivers, one.Take);
        }

        private Vector3 Flown(string name, Vector3 before, Action<Entity> change)
        {
            var map = new SavedMap();
            return Written(map, new WrittenSave(map).With(new WrittenEntity(2, name).Three(VELOCITY, before)),
                level => change(level.Find(2))).Entity(2).Three(VELOCITY);
        }
    }
}
