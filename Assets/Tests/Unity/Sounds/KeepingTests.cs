using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine;
using UnityEngine.TestTools;

namespace Overdue.Tests
{
    /// <summary>What is kept, and what is let go of: spec.md, 5.</summary>
    public sealed class KeepingTests
    {
        private const int LARGE_SAMPLES = 441000;
        private const long MOST_KEPT = 128_000_000;

        // Twice as much as may be kept, all with the same samples.
        private const int TOO_MANY = 150;

        private SoundRoom room;

        [SetUp]
        public void Begin() => room = new SoundRoom();

        [TearDown]
        public void End() => room.Dispose();

        [UnityTest]
        public IEnumerator TheSameSoundIsNotMadeTwice()
        {
            Sound tone = MadeUpSounds.Tone(500, 0.1f);
            room.Begin(tone);
            yield return room.Pass(3);
            int clips = SoundRoom.Count<AudioClip>();
            for (int time = 0; time < 5; time++)
            {
                room.Heard.Sounds.Clear();
                yield return room.Pass(3);
                room.Begin(tone);
                room.Begin(tone);
                yield return room.Pass(3);
            }

            Assert.That(SoundRoom.Count<AudioClip>(), Is.EqualTo(clips));
        }

        [UnityTest]
        public IEnumerator ALotIsLetGoOfWithTheLevel()
        {
            room.Leave();
            int others = SoundRoom.Count<AudioClip>();
            List<Sound> sounds = MakeTooMany();
            HeardSound music = room.Begin(MadeUpSounds.Tone(500));
            yield return HearEach(sounds);
            Assert.That(SoundRoom.Count<AudioClip>() - others, Is.EqualTo(TOO_MANY + 1), "Too early.");

            room.Output.Drop();
            int kept = SoundRoom.Count<AudioClip>() - others - 1;
            Assert.That(kept * (long)LARGE_SAMPLES * sizeof(float), Is.InRange(MOST_KEPT / 2, MOST_KEPT * 11 / 10));

            // Those heard last are still there, and the one that is heard all the time is too.
            yield return HearEach(sounds.Skip(TOO_MANY - kept).ToList());
            Assert.That(SoundRoom.Count<AudioClip>() - others - 1, Is.EqualTo(kept));
            room.Take();
            yield return room.Pass(3);
            yield return room.Listen(5);
            Assert.That(room.Heard.Sounds.Single(), Is.SameAs(music));
            Assert.That(room.Mixed.OnTheLeft(500), Is.GreaterThan(MadeUpSounds.LOUDNESS / 2));
        }

        [UnityTest]
        public IEnumerator WhatWasLetGoOfIsHeardAgain()
        {
            room.Leave();
            List<Sound> sounds = MakeTooMany();
            Sound first = MadeUpSounds.Tone(500);
            room.Begin(first);
            yield return room.Pass(1);
            room.Heard.Sounds.Clear();
            yield return HearEach(sounds);
            room.Output.Drop();
            room.Take();
            room.Begin(first);
            yield return room.Pass(2);
            yield return room.Listen(5);
            Assert.That(room.Mixed.OnTheLeft(500), Is.GreaterThan(MadeUpSounds.LOUDNESS / 2));
        }

        [UnityTest]
        public IEnumerator NothingIsLeftInTheEnd()
        {
            room.Leave();
            var before = (SoundRoom.Count<GameObject>(), SoundRoom.Count<AudioClip>(), SoundRoom.Count<AudioSource>());
            var other = new SoundRoom { IsPaced = true };
            other.Begin(MadeUpSounds.Tone(500));
            other.BeginAt(MadeUpSounds.Tone(700), 100, 0);
            other.Begin(MadeUpSounds.PackedStairs());
            yield return other.Pass(30);
            string[] unpacked = Directory.GetFiles(other.Folder);
            Assert.That(unpacked, Is.Not.Empty);
            other.Heard.Sounds.RemoveAt(0);
            yield return other.Pass(1);

            // One is still being unpacked as all ends.
            other.Begin(MadeUpSounds.LongPacked(100));
            yield return other.Pass(1);
            other.Leave();
            (other.Output as IDisposable)?.Dispose();
            for (double until = Time.realtimeSinceStartupAsDouble + 1; Time.realtimeSinceStartupAsDouble < until;)
            {
                yield return null;
            }

            Assert.That(
                (SoundRoom.Count<GameObject>(), SoundRoom.Count<AudioClip>(), SoundRoom.Count<AudioSource>()),
                Is.EqualTo(before));
            Assert.That(!Directory.Exists(other.Folder) || Directory.GetFiles(other.Folder).Length == 0);
        }

        private static List<Sound> MakeTooMany()
        {
            float[] samples = new float[LARGE_SAMPLES];
            return Enumerable.Range(0, TOO_MANY)
                .Select(number => new Sound($"sound/made/large_{number}.wav", 10f, 44100, 1, samples)).ToList();
        }

        private IEnumerator HearEach(IEnumerable<Sound> sounds)
        {
            foreach (Sound sound in sounds)
            {
                HeardSound heard = room.Begin(sound);
                yield return room.Pass(1);
                room.Heard.Sounds.Remove(heard);
            }

            yield return room.Pass(1);
        }
    }
}
