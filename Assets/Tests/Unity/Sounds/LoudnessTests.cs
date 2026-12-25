using System.Collections;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine.TestTools;

namespace Overdue.Tests
{
    /// <summary>How loud it is: spec.md, 1.</summary>
    public sealed class LoudnessTests
    {
        private const float FULL = MadeUpSounds.LOUDNESS * MadeUpSounds.OF_BOTH;
        private const float SILENCE = 0.0005f;

        private SoundRoom room;

        [SetUp]
        public void Begin() => room = new SoundRoom();

        [TearDown]
        public void End() => room.Dispose();

        [UnityTest]
        public IEnumerator ItIsAsLoudAsItSays([Values(1f, 0.5f, 0.1f)] float loudness)
        {
            room.Begin(MadeUpSounds.Tone(500), loudness);
            yield return room.Pass(2);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(FULL * loudness).Within(5).Percent);
            Assert.That(room.Mixed.OnTheRight(500), Is.EqualTo(FULL * loudness).Within(5).Percent);
        }

        [UnityTest]
        public IEnumerator ThePlaceDoesNotMakeItSofter([Values(1f, 500f, 100000f)] float distance)
        {
            room.BeginAt(MadeUpSounds.Tone(500), distance, 0).Loudness = 0.5f;
            yield return room.Pass(3);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(FULL / 2).Within(5).Percent);
            Assert.That(room.Mixed.OnTheRight(500), Is.EqualTo(FULL / 2).Within(5).Percent);
        }

        [UnityTest]
        public IEnumerator WhoFliesByIsNotHeardHigher()
        {
            HeardSound sound = room.BeginAt(MadeUpSounds.Tone(500), 5000, 0);
            for (int frame = 0; frame < 5; frame++)
            {
                yield return room.Pass(1);
                sound.Place = new System.Numerics.Vector3(5000 - 900 * frame, 0, 0);
            }

            yield return room.Listen(1);
            for (int frame = 0; frame < 4; frame++)
            {
                sound.Place = new System.Numerics.Vector3(1000 + 900 * frame, 0, 0);
                yield return room.Pass(1);
            }

            Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(FULL).Within(10).Percent);
        }

        [UnityTest]
        public IEnumerator ItGetsSofterAndLouder()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(5);
            foreach (float loudness in new[] { 0.3f, 0.8f })
            {
                sound.Loudness = loudness;
                yield return room.Pass(1);
                yield return room.Listen(5);
                Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(FULL * loudness).Within(5).Percent);
            }
        }

        [UnityTest]
        public IEnumerator ItChangesWithoutACrack()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(2);
            yield return room.Listen(2);
            sound.Loudness = 0.2f;
            yield return room.Pass(3);
            sound.Loudness = 1f;
            yield return room.Pass(3);
            Assert.That(room.Mixed.LargestStep(), Is.LessThan(1.2f * MixedSound.StepOf(500, FULL)));
        }

        [UnityTest]
        public IEnumerator ItIsAsLoudInTheSameFrame()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(5);
            sound.Loudness = 0f;
            yield return room.Listen(1);
            Assert.That(room.Mixed.Loudest(after: 0.01f), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator ManyAreHeardAtOnce()
        {
            const int MANY = 60;
            const float SOFT = 0.02f;
            for (int number = 0; number < MANY; number++)
            {
                room.Begin(MadeUpSounds.Tone(300 + 100 * number, 1f, 1f), number == 0 ? SOFT / 4 : SOFT);
            }

            yield return room.Pass(3);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(300), Is.GreaterThan(SOFT / 4 * 0.6f));
            Assert.That(room.Mixed.OnTheLeft(200 + 100 * MANY), Is.GreaterThan(SOFT * 0.5f));
        }
    }
}
