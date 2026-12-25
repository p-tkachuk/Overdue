using System.Collections;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine.TestTools;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>From which side it is heard: spec.md, 1.</summary>
    public sealed class SideTests
    {
        private const float FULL = MadeUpSounds.LOUDNESS;
        private const float BOTH = FULL * MadeUpSounds.OF_BOTH;
        private const float SILENCE = 0.01f;

        private SoundRoom room;

        [SetUp]
        public void Begin() => room = new SoundRoom();

        [TearDown]
        public void End() => room.Dispose();

        // An eye without angles looks along +X, with +Y on its left.
        [UnityTest]
        public IEnumerator WhatIsAtTheSideComesFromThatSide([Values(-300f, 300f)] float y)
        {
            yield return Hear(new Vector3(0, y, 0), Vector3.Zero, Vector3.Zero);
            IsFrom(y > 0 ? -1 : 1);
        }

        [UnityTest]
        public IEnumerator WhatIsAheadOrBehindComesFromBoth([Values(-300f, 300f)] float x)
        {
            yield return Hear(new Vector3(x, 0, 0), Vector3.Zero, Vector3.Zero);
            IsFrom(0);
        }

        [UnityTest]
        public IEnumerator WhatIsAboveComesFromBoth([Values(-300f, 300f)] float z)
        {
            yield return Hear(new Vector3(0, 0, z), Vector3.Zero, Vector3.Zero);
            IsFrom(0);
        }

        [UnityTest]
        public IEnumerator WhatIsWhereTheEarIsComesFromBoth([Values(0f, 90f)] float yaw)
        {
            var place = new Vector3(700, -300, 50);
            yield return Hear(place, place, new Vector3(0, yaw, 0));
            IsFrom(0);
        }

        [UnityTest]
        public IEnumerator WhatIsBetweenComesMoreFromItsSide()
        {
            yield return Hear(new Vector3(300, -300, 0), Vector3.Zero, Vector3.Zero);
            Assert.That(room.Mixed.OnTheRight(500), Is.GreaterThan(1.5f * room.Mixed.OnTheLeft(500)));
            Assert.That(room.Mixed.OnTheLeft(500), Is.GreaterThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator TheEarTurnsAround([Values(90f, -90f)] float yaw)
        {
            // To the left of it, what was ahead is on the right.
            yield return Hear(new Vector3(300, 0, 0), Vector3.Zero, new Vector3(0, yaw, 0));
            IsFrom(yaw > 0 ? 1 : -1);
        }

        [UnityTest]
        public IEnumerator WhoLooksDownHearsTheSidesAsBefore()
        {
            yield return Hear(new Vector3(0, 300, 0), Vector3.Zero, new Vector3(80, 0, 0));
            IsFrom(-1);
        }

        [UnityTest]
        public IEnumerator WhoLooksDownAndAwayHearsTheOtherSide()
        {
            // Turned about first, and then down: what is along +Y is on the right of who looks along -X.
            yield return Hear(new Vector3(0, 300, 0), Vector3.Zero, new Vector3(60, 180, 0));
            IsFrom(1);
        }

        [UnityTest]
        public IEnumerator TheEarIsWhereItSays()
        {
            yield return Hear(new Vector3(1000, 2000, 500), new Vector3(1000, 2300, 500), Vector3.Zero);
            IsFrom(1);
        }

        [UnityTest]
        public IEnumerator TheEarGoesOnTurningAndWalking()
        {
            // Turned about, then past what is heard, and back again.
            var there = new Vector3(600, 0, 0);
            room.BeginAt(MadeUpSounds.Tone(500), 300, 0);
            foreach ((Vector3 ear, float yaw, int side) in new[]
                { (Vector3.Zero, 90f, 1), (Vector3.Zero, -90f, -1), (there, -90f, 1), (Vector3.Zero, -90f, -1) })
            {
                room.Heard.Ear = new Eye(ear, new Vector3(0, yaw, 0), 90f);
                yield return room.Pass(3);
                yield return room.Listen(5);
                IsFrom(side);
            }
        }

        [UnityTest]
        public IEnumerator ItGoesToTheOtherSideAtOnce()
        {
            HeardSound sound = room.BeginAt(MadeUpSounds.Tone(500), 0, 300);
            yield return room.Pass(5);
            sound.Place = new Vector3(0, -300, 0);
            yield return room.Pass(1);
            yield return room.Listen(5);
            IsFrom(1);
            room.Heard.Ear = new Eye(Vector3.Zero, new Vector3(0, 180, 0), 90f);
            yield return room.Pass(1);
            yield return room.Listen(5);
            IsFrom(-1);
        }

        [UnityTest]
        public IEnumerator AnEarThatTurnsChangesNothingOfWhatIsEverywhere()
        {
            room.Begin(MadeUpSounds.Pair(500, 900));
            room.Heard.Ear = new Eye(new Vector3(700, 0, 0), new Vector3(20, 90, 0), 90f);
            yield return room.Pass(3);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(FULL).Within(5).Percent);
            Assert.That(room.Mixed.OnTheRight(900), Is.EqualTo(FULL).Within(5).Percent);
            Assert.That(room.Mixed.OnTheLeft(900), Is.LessThan(SILENCE));
            Assert.That(room.Mixed.OnTheRight(500), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator TwoChannelsAtAPlaceComeFromItsSide()
        {
            room.BeginAt(MadeUpSounds.Pair(500, 900), 0, 300);
            yield return room.Pass(3);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.GreaterThan(FULL / 3));
            Assert.That(room.Mixed.OnTheLeft(900), Is.GreaterThan(FULL / 3));
            Assert.That(room.Mixed.OnTheRight(500) + room.Mixed.OnTheRight(900), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator APlaceCanComeAndGo()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(3);
            sound.Place = new Vector3(0, 300, 0);
            yield return room.Pass(3);
            yield return room.Listen(5);
            IsFrom(-1);
            sound.Place = null;
            yield return room.Pass(3);
            yield return room.Listen(5);
            IsFrom(0);
        }

        private IEnumerator Hear(Vector3 place, Vector3 ear, Vector3 angles)
        {
            room.Heard.Ear = new Eye(ear, angles, 90f);
            room.BeginAt(MadeUpSounds.Tone(500), place.X, place.Y, place.Z);
            yield return room.Pass(3);
            yield return room.Listen(5);
        }

        // From the left for -1, from the right for 1, and from both for 0.
        private void IsFrom(int side)
        {
            IsAbout(room.Mixed.OnTheLeft(500), side == 0 ? BOTH : side < 0 ? FULL : 0f);
            IsAbout(room.Mixed.OnTheRight(500), side == 0 ? BOTH : side > 0 ? FULL : 0f);
        }

        private static void IsAbout(float heard, float meant) => Assert.AreEqual(meant, heard, SILENCE);
    }
}
