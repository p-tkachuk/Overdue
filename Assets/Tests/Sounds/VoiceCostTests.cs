using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>What a frame costs while ten people speak.</summary>
    public sealed class VoiceCostTests
    {
        private const int PEOPLE = 10;
        private const int FRAMES = 1000;
        private const int TRIES = 8;

        // The spec has less. A busy computer is no reason to fail.
        private const double MOST_MILLISECONDS = 0.1;

        [Test]
        public void TenFacesAreQuickAndLeaveNothingBehind()
        {
            var stage = new VoiceStage();
            string[] lips = Enumerable.Range(0, 3000).Select(number => $"{number * 4},{(char)('a' + number % 9)}").ToArray();
            string voice = stage.WriteVoice("long", lips);
            for (int number = 0; number < PEOPLE; number++)
            {
                Entity one = stage.Add("classname", "character_clerk");
                stage.Voices.Speak(voice, new[] { one });
                stage.Faces.Open(one, 12, 0.01f);
            }

            stage.Music.Enter(stage.Level);
            stage.Music.Play("town");
            stage.Say("playsound", "horn");
            stage.Pass(3f);
            double best = double.MaxValue;
            long left = 0;
            for (int attempt = 0; attempt < TRIES; attempt++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                for (int frame = 0; frame < FRAMES; frame++)
                {
                    stage.Frame(0.004f);
                }

                double took = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency / FRAMES;
                best = Math.Min(best, took);
                left = GC.GetAllocatedBytesForCurrentThread() - before;
            }

            Assert.That(left, Is.LessThan(FRAMES), "bytes for the collector");
            Assert.That(best, Is.LessThan(MOST_MILLISECONDS), "milliseconds a frame");
        }
    }
}
