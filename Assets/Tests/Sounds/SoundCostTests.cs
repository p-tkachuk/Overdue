using System;
using System.Diagnostics;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>That a level full of sounds costs next to nothing.</summary>
    public sealed class SoundCostTests
    {
        private const int SOUNDS = 120;
        private const int FRAMES = 300;

        // Several times what the spec allows, as other programs take their time too.
        private const double MOST_MILLISECONDS = 1;

        [Test]
        public void AFullLevelIsQuickAndLeavesNothingBehind()
        {
            var stage = new SoundStage();
            stage.AddLeader();
            for (int index = 0; index < SOUNDS; index++)
            {
                stage.AddHum("hum" + index % 10, new Vector3(index * 40f, 0f, 0f), "attenuation", "0.5");
            }

            for (int index = 0; index < SOUNDS; index++)
            {
                Entity bell = stage.Add("target_speaker", Vector3.Zero, "noise", "bell", "wait", "1000", "random", "3");
                bell.Mover = new Motion { IsOn = true };
                stage.Add("light", Vector3.Zero, "light", "300");
            }

            stage.Space.Add(new Vector3(-500f, 100f, -500f), new Vector3(5000f, 200f, 500f));
            stage.Pass(3f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            double best = double.MaxValue;
            for (int frame = 0; frame < FRAMES; frame++)
            {
                stage.Ear = new Vector3(frame, frame % 2 * 400f, 0f);
                long start = Stopwatch.GetTimestamp();
                stage.Frame(0.01f);
                best = Math.Min(best, (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
            }

            long left = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(best, Is.LessThan(MOST_MILLISECONDS));
            Assert.That(left / FRAMES, Is.LessThan(200), "bytes in a frame");
        }

        [Test]
        public void OnlyWhatCanBeHeardLooksForWalls()
        {
            var stage = new SoundStage();
            stage.AddHum("near", new Vector3(100f, 0f, 0f));
            for (int index = 0; index < SOUNDS; index++)
            {
                stage.AddHum("far", new Vector3(5000f, index, 0f));
            }

            stage.Pass(1f);
            int before = stage.Space.Asked;
            stage.Ear = new Vector3(1f, 0f, 0f);
            stage.Frame(0.02f);
            Assert.That(stage.Space.Asked - before, Is.InRange(1, 4), "lines for the one that is near");
            before = stage.Space.Asked;
            stage.Pass(1f);
            Assert.That(stage.Space.Asked, Is.EqualTo(before), "lines while nothing moves");
        }
    }
}
