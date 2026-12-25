using System;
using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>What a frame costs: spec.md, 7.</summary>
    public sealed class OutputCostTests
    {
        private const int SOUNDS = 120;
        private const int FRAMES = 200;

        // Of memory in all these frames: a list may still grow once or twice.
        private const int MOST_ASKED_FOR = 5;

        // Milliseconds of the fastest frame, so that it does not count what else the computer has to do.
        private const double MOST = 2;

        private SoundRoom room;
        private object kept;

        [SetUp]
        public void Begin()
        {
            room = new SoundRoom();
            Sound tone = MadeUpSounds.Tone(500);
            for (int number = 0; number < SOUNDS; number++)
            {
                room.BeginAt(tone, number, 0).Loudness = number % 10 == 0 ? 0f : 0.001f;
            }
        }

        [TearDown]
        public void End() => room.Dispose();

        [UnityTest]
        public IEnumerator AFrameLeavesNoGarbage()
        {
            yield return room.Pass(3);
            PlayOften();
            Assert.That(CountGarbage(() => PlayOften()), Is.LessThan(MOST_ASKED_FOR));
        }

        [UnityTest]
        public IEnumerator AFrameIsQuick()
        {
            yield return room.Pass(3);
            PlayOften();
            double fastest = PlayOften();
            TestContext.WriteLine($"{fastest:0.000} ms");
            Assert.That(fastest, Is.LessThan(MOST));
        }

        // Everything moves and changes. The fastest frame is given, in milliseconds.
        private double PlayOften()
        {
            double fastest = double.MaxValue;
            for (int frame = 0; frame < FRAMES; frame++)
            {
                room.Heard.Ear = new Eye(new Vector3(frame, 0, 0), new Vector3(0, frame, 0), 90f);
                for (int number = 0; number < SOUNDS; number++)
                {
                    HeardSound sound = room.Heard.Sounds[number];
                    sound.Place = new Vector3(number, frame, 0);
                    sound.Rate = 1f + frame % 5 * 0.1f;
                    if (sound.Loudness > 0f)
                    {
                        sound.Loudness = 0.001f + frame % 7 * 0.0001f;
                    }
                }

                long begun = Stopwatch.GetTimestamp();
                room.Output.Play(room.Heard);
                fastest = Math.Min(fastest, (Stopwatch.GetTimestamp() - begun) * 1000.0 / Stopwatch.Frequency);
            }

            return fastest;
        }

        private int CountGarbage(Action act)
        {
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            kept = new byte[1];
            act();
            recorder.enabled = false;
            Assert.That(recorder.sampleBlockCount, Is.GreaterThan(0), "Nothing is counted at all.");
            return recorder.sampleBlockCount - 1;
        }
    }
}
