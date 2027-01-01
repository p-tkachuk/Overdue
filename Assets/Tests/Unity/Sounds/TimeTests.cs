using System.Collections;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine;
using UnityEngine.TestTools;

namespace Overdue.Tests
{
    /// <summary>When it begins, how far on it is and when it ends: spec.md, 2.</summary>
    public sealed class TimeTests
    {
        private const float FULL = MadeUpSounds.LOUDNESS * MadeUpSounds.OF_BOTH;
        private const float SILENCE = 0.0005f;

        private SoundRoom room;

        [SetUp]
        public void Begin() => room = new SoundRoom();

        [TearDown]
        public void End() => room.Dispose();

        [UnityTest]
        public IEnumerator ItBeginsInItsFirstFrame()
        {
            room.Begin(MadeUpSounds.Tone(500));
            yield return room.Listen(1);
            Assert.That(room.Mixed.Loudest(), Is.GreaterThan(FULL / 2));
        }

        [UnityTest]
        public IEnumerator ItBeginsWhereItSays([Values(0f, 0.5f, 1.3f)] float at)
        {
            room.Begin(MadeUpSounds.Stairs(), at: at + 0.05f);
            yield return room.Listen(4);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo((int)(at / MadeUpSounds.STAIR + 0.01f)));
        }

        [UnityTest]
        public IEnumerator ItIsNotPutBackToWhereItSays()
        {
            // A little off, as the time of the frames is.
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(2);
            yield return room.Listen(1);
            for (int frame = 0; frame < 10; frame++)
            {
                sound.At += frame % 2 == 0 ? 0.0153f : -0.0153f;
                yield return room.Pass(1);
            }

            Assert.That(room.Mixed.LargestStep(), Is.LessThan(1.2f * MixedSound.StepOf(500, FULL)));
        }

        [UnityTest]
        public IEnumerator WhatIsLoopedOutlastsMoreSoundsThanUnityCanPlay([Values(300, 600)] int many)
        {
            // Of the more ones there are too many even for those that Unity only counts on, and it says so of each.
            LogAssert.ignoreFailingMessages = true;
            room.Begin(MadeUpSounds.Tone(500));
            yield return room.Listen(5);
            float before = room.Mixed.OnTheLeft(500);
            Sound other = MadeUpSounds.Tone(1500, loudness: 0.001f);
            for (int number = 0; number < many; number++)
            {
                room.Begin(other, isLooped: false);
            }

            yield return room.Pass(60);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(before).Within(10).Percent);
        }

        [UnityTest]
        public IEnumerator ItRunsFasterAndSlower([Values(0.5f, 2f, 3f)] float rate)
        {
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(3);
            sound.Rate = rate;
            yield return room.Pass(1);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500 * rate), Is.EqualTo(FULL).Within(5).Percent);
            Assert.That(room.Mixed.OnTheLeft(500), Is.LessThan(FULL / 10));
        }

        [UnityTest]
        public IEnumerator WhatStandsStillIsSilentAndGoesOnFromThere()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Stairs());
            yield return room.Pass(23);
            sound.Rate = 0f;
            yield return room.Pass(1);
            yield return room.Listen(20);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));
            sound.Rate = 1f;
            yield return room.Listen(4);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator WhatStandsStillFromTheBeginningBeginsLater()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Stairs(), at: 0.65f);
            sound.Rate = 0f;
            yield return room.Listen(10);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));
            sound.Rate = 1f;
            yield return room.Listen(4);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator ALoopHasNoSeam()
        {
            room.Begin(MadeUpSounds.Tone(500, 0.1f));
            yield return room.Pass(2);
            yield return room.Listen(30);
            Assert.That(room.Mixed.LargestStep(), Is.LessThan(1.2f * MixedSound.StepOf(500, FULL)));
            Assert.That(room.Mixed.OnTheLeft(500), Is.EqualTo(FULL).Within(3).Percent);
        }

        [UnityTest]
        public IEnumerator WhatIsHeardOnceEnds()
        {
            room.Begin(MadeUpSounds.Tone(500, 0.2f), isLooped: false);
            yield return room.Listen(8);
            Assert.That(room.Mixed.Loudest(after: 0.1f), Is.GreaterThan(FULL / 2));
            yield return room.Pass(5);
            yield return room.Listen(10);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator WhatNobodyHearsGoesOnAllTheSame()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Stairs(), loudness: 0f);
            yield return room.Listen(42);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));
            sound.Loudness = 1f;
            yield return room.Listen(4);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(4));
            sound.Loudness = 0f;
            yield return room.Pass(36);
            sound.Loudness = 1f;
            yield return room.Listen(4);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(8));
        }

        [UnityTest]
        public IEnumerator WhatIsTakenAwayIsSilentAtOnce([Values] bool isLooped)
        {
            room.Begin(MadeUpSounds.Tone(500), isLooped: isLooped);
            room.Begin(MadeUpSounds.Tone(900));
            yield return room.Pass(20);
            room.Heard.Sounds.RemoveAt(0);
            yield return room.Pass(1);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.LessThan(SILENCE));
            Assert.That(room.Mixed.OnTheLeft(900), Is.EqualTo(FULL).Within(5).Percent);
        }

        [UnityTest]
        public IEnumerator WhatEndsByItselfIsPlayedToItsEnd()
        {
            room.Begin(MadeUpSounds.Tone(500), isLooped: false);
            yield return room.Pass(45);
            room.Heard.Sounds.Clear();
            yield return room.Listen(10);
            Assert.That(room.Mixed.Loudest(after: 0.06f), Is.GreaterThan(FULL / 2));
            Assert.That(room.Mixed.Loudest(after: 0.15f), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator WhatIsPlayedToItsEndDoesNotPileUp()
        {
            const int MANY = 40;
            int others = SoundRoom.Count<AudioSource>();
            Sound tone = MadeUpSounds.Tone(500, 0.1f);
            for (int number = 0; number < MANY; number++)
            {
                room.Begin(tone, isLooped: false);
                yield return room.Pass(3);
                room.Heard.Sounds.Clear();
                yield return room.Pass(1);
            }

            Assert.That(SoundRoom.Count<AudioSource>() - others, Is.LessThan(MANY / 2));
        }

        [UnityTest]
        public IEnumerator ALoopThatIsTakenAwayNearItsEndIsSilentAtOnce()
        {
            room.Begin(MadeUpSounds.Tone(500));
            yield return room.Pass(45);
            room.Heard.Sounds.Clear();
            yield return room.Listen(5);
            Assert.That(room.Mixed.Loudest(after: 0.01f), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator WhatStandsStillNearItsEndIsNotHeardAgain()
        {
            HeardSound sound = room.Begin(MadeUpSounds.Tone(500), isLooped: false);
            yield return room.Pass(45);
            sound.Rate = 0f;
            yield return room.Pass(2);
            room.Heard.Sounds.Clear();
            yield return room.Listen(10);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator TheSameSoundIsHeardTwiceAtOnce()
        {
            Sound stairs = MadeUpSounds.Stairs();
            HeardSound one = room.Begin(stairs, at: 0.05f);
            room.Begin(stairs, at: 1.05f);
            yield return room.Listen(4);
            Assert.That(MadeUpSounds.IsIn(room.Mixed, 0) && MadeUpSounds.IsIn(room.Mixed, 5));
            room.Heard.Sounds.Remove(one);
            yield return room.Pass(5);
            yield return room.Listen(5);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(6));
            Assert.That(MadeUpSounds.IsIn(room.Mixed, 1), Is.False);
        }

        [UnityTest]
        public IEnumerator ManyComeAndGo()
        {
            const int MANY = 60;
            int others = SoundRoom.Count<AudioSource>();
            Sound tone = MadeUpSounds.Tone(500, 0.1f);
            for (int number = 0; number < MANY; number++)
            {
                room.Begin(tone, isLooped: false);
                yield return room.Pass(1);
            }

            room.Begin(MadeUpSounds.Stairs(), at: 0.65f);
            yield return room.Pass(1);
            room.Heard.Sounds.RemoveAll(sound => !sound.IsLooped);
            yield return room.Pass(7);
            yield return room.Listen(5);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(4));
            Assert.That(room.Mixed.OnTheLeft(500), Is.LessThan(FULL / 20));
            Assert.That(SoundRoom.Count<AudioSource>() - others, Is.LessThan(MANY / 2), "Those that are over pile up.");
        }
    }
}
