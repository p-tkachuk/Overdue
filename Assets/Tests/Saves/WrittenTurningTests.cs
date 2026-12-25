using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Doors that turn, in the midst of their way. They turn by 20 degrees in a second, and the tick is 500.</summary>
    internal sealed class WrittenTurningTests : WriteTestBase
    {
        private const int CHOOSES_ITS_SIDE = 0x100;
        private const float NEAR = 0.001f;

        private static readonly Vector3 AWAY = new Vector3(0f, 90f, 0f), HOME = new Vector3(0f, 10f, 0f);

        [TestCase(Stage.Leaving, 40f, 2, 15, 20f, 525)]
        [TestCase(Stage.Returning, 40f, 3, 14, -20f, 515)]
        public void ItTurnsOnForAllWholeTicksOfTheRest(Stage stage, float yaw, int where, int atEnd, float speed, int until)
        {
            UnpackedSave.SavedNumbers door = Turning(stage, new Vector3(0f, yaw, 0f), AWAY);

            Assert.That((door.Whole(1988), door.Whole(1696), door.Whole(2024)), Is.EqualTo((where, 3, atEnd)));
            Assert.That(door.Float(1772), Is.EqualTo((float)(until * 0.1)));
            Assert.That(Vector3.Distance(door.Three(1872), new Vector3(0f, speed, 0f)), Is.LessThan(NEAR));
        }

        [Test]
        public void ItTurnsAboutAllAxesAsFastAsAboutOne()
        {
            UnpackedSave.SavedNumbers door = Turning(Stage.Leaving, Vector3.Zero, new Vector3(30f, 0f, -40f));

            Assert.That((door.Whole(1696), door.Float(1772)), Is.EqualTo((3, (float)(525 * 0.1))));
            Assert.That(Vector3.Distance(door.Three(1872), new Vector3(12f, 0f, -16f)), Is.LessThan(NEAR));
        }

        [Test]
        public void APartOfATickIsNotCounted() =>
            Assert.That(Turning(Stage.Leaving, new Vector3(0f, 85.1f, 0f), AWAY).Float(1772), Is.EqualTo(50.2f));

        [TestCase(89.5f, 5f)]
        [TestCase(90f, 0f)]
        public void WhatIsLeftForLessThanATickIsDoneInTheNextOne(float yaw, float speed)
        {
            UnpackedSave.SavedNumbers door = Turning(Stage.Leaving, new Vector3(0f, yaw, 0f), AWAY);

            Assert.That((door.Whole(1696), door.Float(1772), door.Three(1872)), Is.EqualTo((2, 50.1f, new Vector3(0f, speed, 0f))));
        }

        // Whoever begins its way again may choose the other side.
        [Test]
        public void ADoorThatOpensAwayFromTheLeaderStaysOnItsSide()
        {
            var side = new Vector3(0f, -90f, 0f);

            UnpackedSave.SavedNumbers door = Turning(Stage.Leaving, new Vector3(0f, -30f, 0f), side, CHOOSES_ITS_SIDE);

            Assert.That((door.Whole(1696), door.Three(1932), door.Whole(200)), Is.EqualTo((3, side, CHOOSES_ITS_SIDE)));
            Assert.That(Vector3.Distance(door.Three(1872), new Vector3(0f, -20f, 0f)), Is.LessThan(NEAR));
        }

        [Test]
        public void ItHasNoWayFromPlaceToPlace()
        {
            UnpackedSave.SavedNumbers door = Turning(Stage.Leaving, Vector3.Zero, AWAY);

            Assert.That((door.Three(1860), door.Three(1992), door.Float(2016)), Is.EqualTo((Vector3.Zero, Vector3.Zero, 0f)));
        }

        // A door at its place, shut, and what it is like once it is on its way.
        private UnpackedSave.SavedNumbers Turning(Stage stage, Vector3 angles, Vector3 away, int flags = 0)
        {
            WrittenEntity door = new WrittenEntity(2, "func_door_rotating").Whole(1988, 1).Whole(1696, 33).Whole(200, flags)
                .Three(1908, HOME).Three(1848, AWAY).Three(1932, AWAY).Float(1972, 20f).Whole(272, 3);
            return Changed(door, one =>
            {
                one.PutAt(one.Place, angles);
                one.Mover.Stage = stage;
                one.Mover.AwayAngles = away;
            }, "classname", "func_door_rotating", "spawnflags", flags.ToString());
        }
    }
}
