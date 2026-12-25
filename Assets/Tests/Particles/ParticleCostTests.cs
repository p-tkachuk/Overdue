using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// How long it takes. The limits are wider than those of the spec, as a computer that does other things too is
    /// slower.
    /// </summary>
    public sealed class ParticleCostTests
    {
        private const int PLUMES = 100;
        private const int FRAMES = 200;

        private ParticleStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ParticleStage();
            stage.Files.AddScript(
                "smoke", "generator : a", "flow : 1000 : 0 : 50", "alpha : 0 : 0 : 0", "alpha : 500 : 0 : 255",
                "alpha : 1000 : 0 : 0", "radius : 0 : 0 : 1", "radius : 1000 : 0 : 9", "color : 0 : 0 : 0x404040",
                "color : 1000 : 0 : 0xFFFFFF", "genrotate : -1 : 1 : 1", "angle : 0 : 0 : 0 : 30",
                "initvel : 0 : 0 : 20 : 40", "genresist : 0.5", "genaccel : 0 : 0 : 10");
        }

        [Test]
        public void AFullLevelIsQuickAndLeavesNothingBehind()
        {
            for (int index = 0; index < PLUMES; index++)
            {
                stage.Add("prop_chimney", new Vector3(index * 10f, 0f, 0f), "npsimple", "smoke");
            }

            for (int index = 0; index < 20; index++)
            {
                stage.Add("spew", Vector3.Zero, "message", new SprayDigits { Pause = 50, Speed = 20 }.ToString());
            }

            // Twice as much room as is needed, so that the list itself does not grow.
            var patches = new List<Patch>(4 * PLUMES * 50);
            stage.Sixtieths(240);
            Assert.That(stage.Seen.Count, Is.EqualTo(5400).Within(200));
            long garbage = GC.GetAllocatedBytesForCurrentThread();
            var watch = new Stopwatch();
            double best = double.MaxValue;
            for (int index = 0; index < FRAMES; index++)
            {
                patches.Clear();
                stage.Clock.Advance(ParticleStage.SIXTIETH, false, false);
                watch.Restart();
                stage.Particles.Frame(stage.Eye, patches);
                best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
            }

            garbage = GC.GetAllocatedBytesForCurrentThread() - garbage;
            // In Unity's Editor it takes eight times as long as in .NET.
            Assert.That(best, Is.LessThan(10.0), "milliseconds");
            Assert.That(garbage, Is.LessThan(20_000L), "bytes in 200 frames");
        }

        [Test]
        public void HoursPassAtOnce()
        {
            Entity entity = stage.Add("prop_chimney", Vector3.Zero, "npsimple", "smoke");
            stage.Pass(1.5f);
            int before = stage.Seen.Count;
            double best = double.MaxValue;
            for (int index = 0; index < 5; index++)
            {
                var watch = Stopwatch.StartNew();
                stage.Particles.Hurry(entity, 0, 3 * 3600f);
                best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
            }

            Assert.That(best, Is.LessThan(30.0), "milliseconds");
            stage.Frame(0.001f);
            Assert.That(stage.Seen.Count, Is.EqualTo(before).Within(1));
        }
    }
}
