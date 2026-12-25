using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>When particles come, and how many.</summary>
    public sealed class GeneratorTests
    {
        // They last longer than any test, so that what is seen is how many have come.
        private const string LASTING = "alpha : 600000 : 0 : 255";

        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage();

        [Test]
        public void AFlowLetsOneOutEachTimeItsSumIsWhole()
        {
            stage.Stream("generator : a", "flow : 1000 : 0 : 10", LASTING);
            Assert.That(CountAt(0.095f), Is.Zero);
            Assert.That(CountAt(0.105f), Is.EqualTo(1));
            Assert.That(CountAt(0.195f), Is.EqualTo(1));
            Assert.That(CountAt(0.205f), Is.EqualTo(2));
            Assert.That(CountAt(1.005f), Is.EqualTo(10));
        }

        [Test]
        public void AFastFlowLosesNothing()
        {
            stage.Stream("generator : a", "flow : 1000 : 0 : 300", LASTING);
            Assert.That(CountAt(1.005f), Is.EqualTo(301).Within(2));
        }

        [Test]
        public void TheSumGoesOnFromCycleToCycle()
        {
            // 0.7 of a particle in each cycle of 0.07 seconds.
            stage.Stream("generator : a", "flow : 70 : 0 : 10", LASTING);
            Assert.That(CountAt(0.695f), Is.EqualTo(6));
            Assert.That(CountAt(3.005f), Is.EqualTo(30).Within(1));
        }

        [Test]
        public void AFlowGoesEvenlyFromRowToRow()
        {
            // 0 to 20 in a second, back to 10 in the next: 10 and 15 particles.
            stage.Stream(
                "generator : a", "flow : 0 : 0 : 0", "flow : 1000 : 0 : 20", "flow : 2000 : 0 : 10", LASTING);
            Assert.That(CountAt(0.5f), Is.EqualTo(2), "a quarter of the first ten");
            Assert.That(CountAt(1.005f), Is.EqualTo(10));
            Assert.That(CountAt(1.505f), Is.EqualTo(18));
            Assert.That(CountAt(1.995f), Is.EqualTo(24));
        }

        [Test]
        public void BeforeItsFirstRowAFlowIsAsThere()
        {
            stage.Stream("generator : a", "flow : 500 : 0 : 20", "flow : 1000 : 0 : 0", LASTING);
            Assert.That(CountAt(0.495f), Is.EqualTo(9));
            Assert.That(CountAt(0.995f), Is.EqualTo(14));
        }

        [Test]
        public void ABurstComesOnceInACycle()
        {
            stage.Stream(
                "generator : a", "burst : 0 : 0 : 2", "burst : 107 : 0 : 3", "burst : 107 : 0 : 4",
                "burst : 305 : 0 : 10", LASTING);
            Assert.That(CountAt(0.01f), Is.EqualTo(2));
            Assert.That(CountAt(0.10f), Is.EqualTo(2));
            Assert.That(CountAt(0.11f), Is.EqualTo(9), "two at the same time");
            Assert.That(CountAt(0.30f), Is.EqualTo(9));
            Assert.That(CountAt(0.31f), Is.EqualTo(21), "that at the end and the first of the next cycle");
            Assert.That(CountAt(0.40f), Is.EqualTo(21));
            Assert.That(CountAt(0.42f), Is.EqualTo(28));
            Assert.That(CountAt(0.62f), Is.EqualTo(40));
        }

        [TestCase("flow : 100 : 0 : 0")]
        [TestCase("angle : 100 : 0 : 0 : 0")]
        [TestCase("initvel : 100 : 0 : 0 : 0")]
        public void TheLastOfItsOwnRowsEndsTheCycle(string line)
        {
            stage.Stream("generator : a", "burst : 0 : 0 : 1", line, LASTING);
            Assert.That(CountAt(0.09f), Is.EqualTo(1));
            Assert.That(CountAt(0.29f), Is.EqualTo(3));
        }

        [TestCase("alpha : 100 : 0 : 255")]
        [TestCase("color : 100 : 0 : 0xFFFFFF")]
        [TestCase("radius : 100 : 0 : 1")]
        [TestCase("texture : 100 : 0 : 0 : 0 : 1 : 1")]
        public void TheLastRowOfTheParticlesEndsTheirLife(string line)
        {
            stage.Stream("generator : a", "burst : 0 : 0 : 1", "flow : 10000 : 0 : 0", line);
            Assert.That(CountAt(0.09f), Is.EqualTo(1));
            Assert.That(CountAt(0.12f), Is.Zero);
        }

        [Test]
        public void ABurstThatFallsOnTheEndOfAFrameComesOnceToo()
        {
            stage.Stream(
                "generator : a", "burst : 50 : 0 : 3", "burst : 125 : 0 : 5", "burst : 1000 : 0 : 1", LASTING);
            for (int index = 0; index < 32; index++)
            {
                stage.Frame(1f / 64f + 0.000001f);
                stage.Frame(0.025f - 1f / 64f - 0.000001f);
            }

            Assert.That(stage.Seen.Count, Is.EqualTo(8));
        }

        [Test]
        public void AFrameOverManyCyclesHasThemAll()
        {
            stage.Stream("generator : a", "burst : 5 : 0 : 2", "flow : 10 : 0 : 100", LASTING);
            stage.Frame(0.093f);
            Assert.That(stage.Seen.Count, Is.EqualTo(27));
        }

        [Test]
        public void OneThatLoopsOnceHasEndedAfterItsCycle()
        {
            Entity entity = stage.Stream(
                "generator : a", "genloop : 1 : 1", "flow : 200 : 0 : 50", "burst : 0 : 0 : 1", "alpha : 100 : 0 : 9");
            Assert.That(stage.Pass(0.19f).Count, Is.GreaterThan(3));
            stage.Pass(0.2f);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(entity.Plumes, Is.Empty);
        }

        [Test]
        public void APlumeLastsAsLongAsOneOfItsGenerators()
        {
            Entity entity = stage.Stream(
                "generator : a", "genloop : 1", "flow : 100 : 0 : 50", "alpha : 100 : 0 : 255",
                "generator : b", "genloop : 1", "flow : 500 : 0 : 50", "alpha : 100 : 0 : 255");
            stage.Pass(0.55f);
            Assert.That(entity.Plumes, Is.Not.Empty);
            Assert.That(stage.Seen.Count, Is.EqualTo(2).Within(1));
            stage.Pass(0.1f);
            Assert.That(entity.Plumes, Is.Empty);
        }

        [TestCase("flow : 1000 : 0 : 50", "radius : 0 : 0 : 3")]
        [TestCase("flow : 0 : 0 : 50", "alpha : 500 : 0 : 255")]
        public void WithoutALifeOrACycleNothingComes(string flow, string life)
        {
            stage.Stream("generator : a", flow, life);
            stage.Pass(0.5f);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void ParticlesOfASingleMillisecondAreSeen()
        {
            stage.Stream("generator : a", "flow : 100 : 0 : 1000", "alpha : 1 : 0 : 255");
            int frames = 0;
            stage.Pass(1f, 0.0163f, () => frames += stage.Seen.Count == 1 ? 1 : 0);
            Assert.That(frames, Is.GreaterThan(55), "of 62");
        }

        [Test]
        public void ABurstInACycleOfASingleMillisecondIsSeenInEveryFrame()
        {
            stage.Stream("generator : a", "burst : 0 : 0 : 1", "initvel : 1 : 0 : 0 : 0", "color : 1 : 0 : 0xFFFFFF");
            int frames = 0, seen = 0;
            stage.Pass(1f, 0.0163f, () =>
            {
                frames++;
                seen += stage.Seen.Count;
            });
            Assert.That(seen, Is.EqualTo(frames));
        }

        [Test]
        public void OneThatFlickersHasEndedOnceNothingIsSeen()
        {
            Entity entity = stage.Stream(
                "generator : a", "genloop : 1", "genflicker : 30 : 0", "burst : 0 : 0 : 1", "flow : 100 : 0 : 0",
                "alpha : 9000 : 0 : 255");
            stage.Pass(0.09f);
            Assert.That(entity.Plumes, Is.Not.Empty, "its generator has not finished");
            stage.Pass(0.5f);
            Assert.That(entity.Plumes, Is.Empty);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void ItHasNotEndedWhileAnyOfThemIsSeen()
        {
            // With one hidden in a hundred there are frames in which none is.
            stage.Stream(
                "generator : a", "genloop : 1", "genflicker : 1 : 0", "burst : 0 : 0 : 100", "flow : 100 : 0 : 0",
                "alpha : 9000 : 0 : 255");
            stage.Pass(3f, 0.02f, () => Assert.That(stage.Seen.Count, Is.GreaterThan(80)));
        }

        [Test]
        public void ByChanceAScriptBeginsAnewAsAWhole()
        {
            // The burst of the first would come once in 10 seconds.
            stage.Stream(
                "generator : a", "burst : 105 : 0 : 1", "flow : 10000 : 0 : 0", LASTING, "radius : 0 : 0 : 2",
                "generator : b", "genrandloop : 200 : 300", "flow : 10000 : 0 : 2", LASTING);
            var times = new List<float>();
            float now = 0f;
            int last = 0;
            stage.Pass(20f, 0.01f, () =>
            {
                now += 0.01f;
                int count = stage.Seen.Count(patch => ParticleStage.SizeOf(patch) > 1.5f);
                if (count > last)
                {
                    Assert.That(count, Is.EqualTo(last + 1));
                    times.Add(now);
                    last = count;
                }
            });
            float[] pauses = times.Skip(1).Zip(times, (next, before) => next - before).ToArray();
            Assert.That(pauses.Min(), Is.InRange(0.19f, 0.25f));
            Assert.That(pauses.Max(), Is.InRange(0.26f, 0.32f));
            int others = stage.Seen.Count - last;
            Assert.That(others, Is.EqualTo(40).Within(2), "the sum of the flow goes on");
        }

        [Test]
        public void OneWhoseNumberIsBeyondTheCycleNeverBeginsAnew()
        {
            stage.Stream(
                "generator : a", "genrandloop : 1000 : 2000", "flow : 300 : 0 : 0", LASTING,
                "generator : b", "burst : 505 : 0 : 1", "flow : 3000 : 0 : 0", LASTING);
            stage.Pass(5.9f);
            Assert.That(stage.Seen.Count, Is.EqualTo(2));
        }

        [TestCase("genvol : 1 : 0 : 0 : 1", 20)]
        [TestCase("genvol : 0 : 1 : 0 : 1", 30)]
        [TestCase("genvol : 1 : 1 : 1 : 1", 30)]
        [TestCase("genvol : 1 : 1 : 1 : 0", 10)]
        [TestCase("genvol : 1 : 1 : 1", 10)]
        public void AFlowCanGoByTheSizeOfTheBox(string line, int expected)
        {
            // 200 by 300 by 50, by its scale.
            var kind = new EntityKind(
                "prop_pool", default, lowest: new Vector3(-100f, -50f, 0f), highest: new Vector3(100f, 50f, 100f));
            Entity entity = stage.Add("prop_pool", kind, Vector3.Zero);
            entity.Look.Scale = new Vector3(1f, 3f, 0.5f);
            stage.Files.AddScript("mist", "generator : a", line, "flow : 1000 : 0 : 10", LASTING);
            stage.Particles.Start(entity, new Plume("mist"));
            stage.Pass(1.005f);
            Assert.That(stage.Seen.Count, Is.EqualTo(expected).Within(1));
        }

        [TestCase(1, 300f, 30)]
        [TestCase(2, 300f, 90)]
        [TestCase(1, 0f, 0)]
        [TestCase(2, 50f, 2)]
        public void AFlowCanGoByTheSpeed(int how, float speed, int expected)
        {
            Entity entity = stage.Stream(
                "generator : a", $"genflowmod : {how}", "flow : 1000 : 0 : 10", LASTING);
            Move(entity, now => new Vector3(0f, speed * now, 0f), 1.02f);
            Assert.That(stage.Seen.Count, Is.EqualTo(expected).Within(1 + expected / 20));
        }

        [TestCase(1f, 40)]
        [TestCase(-1f, 0)]
        public void AFlowCanGoByHowMuchFasterItGets(float way, int expected)
        {
            // Straight up is its direction, and 4 units a second more in each second.
            Entity entity = stage.Stream("generator : a", "genflowmod : 3", "flow : 1000 : 0 : 10", LASTING);
            Move(entity, now => new Vector3(0f, 0f, way * 2f * now * now), 1.05f);
            Assert.That(stage.Seen.Count, Is.EqualTo(expected).Within(3));
        }

        [Test]
        public void ThereAreNeverTooMany()
        {
            stage.Stream("generator : a", "burst : 1 : 0 : 9000", "flow : 10000 : 0 : 0", LASTING);
            stage.Pass(0.1f);
            Assert.That(stage.Seen.Count, Is.EqualTo(8192));
        }

        private void Move(Entity entity, Func<float, Vector3> placeAt, float seconds)
        {
            for (float now = 0f; now < seconds; now += 0.02f)
            {
                entity.PutAt(placeAt(now), Vector3.Zero);
                stage.Frame(0.02f);
            }
        }

        // How many have come by a time, in frames of ten milliseconds. The times of a test have to get later.
        private int CountAt(float seconds)
        {
            stage.Pass(seconds - (float)stage.Clock.Now);
            return stage.Seen.Count;
        }
    }
}
