using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>How the particles of a spray fly.</summary>
    public sealed class SprayFlightTests
    {
        private const uint TIME_ONCE = 0x10000;
        private const uint SINKS = 0x1000;
        private const uint RISES = 0x2000;
        private const uint NOT_ACROSS = 0x100000;
        private const uint NOT_UP = 0x2000000;
        private const uint FAST = 0x4000000;
        private const uint SCATTERS = 0x8000000;
        private const uint TO_THE_FLOOR = 0x10000000;
        private const uint FADES_FAST = 0x800000;

        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage(3);

        // After half a second, with a speed of 40.
        [TestCase(0u, 15f)]
        [TestCase(TIME_ONCE, 30f)]
        [TestCase(FAST, 150f)]
        [TestCase(SINKS, 7.5f)]
        [TestCase(RISES, 22.5f)]
        [TestCase(SINKS | RISES, 7.5f)]
        [TestCase(SINKS | TIME_ONCE, 15f)]
        public void ItGetsFasterAndFaster(uint bits, float expected)
        {
            stage.Spray(new SprayDigits { Speed = 40, Bits = bits, Pause = 0, Most = 1 });
            stage.Sixtieths(31);
            ParticleStage.AssertNear(
                ParticleStage.MiddleOf(stage.Only), new Vector3(0f, 0f, expected), 0.05f);
        }

        [Test]
        public void SpreadMovesTheStartAndTheWay()
        {
            Vector3[] starts = Many(new SprayDigits { Spread = 80 }, 1);
            Assert.That(starts.Select(place => place.Z), Is.All.EqualTo(0f).Within(0.01f));
            Assert.That(starts.Min(place => place.X), Is.InRange(-4.01f, -3.6f));
            Assert.That(starts.Max(place => place.Y), Is.InRange(3.6f, 4.01f));

            // Without the start: the length is always the same.
            SetUp();
            Vector3[] ways = Many(new SprayDigits { Spread = 80, Speed = 99, Bits = FAST }, 61);
            float[] lengths = ways.Select(way => way.Length()).ToArray();
            Assert.That(lengths, Is.All.EqualTo(1485f).Within(6f));
            Vector3[] slopes = ways.Select(way => Vector3.Normalize(way)).ToArray();

            // Up by 0.5 to 2.5, and across by up to 1 to each side.
            Assert.That(slopes.Max(way => Math.Abs(way.X / way.Z)), Is.InRange(1.2f, 2.02f));
            Assert.That(slopes.Average(way => way.X), Is.EqualTo(0f).Within(0.05f));
            Assert.That(slopes.Average(way => way.Z), Is.EqualTo(0.86f).Within(0.04f));
        }

        [TestCase(NOT_ACROSS, false, true)]
        [TestCase(NOT_UP, true, false)]
        [TestCase(NOT_ACROSS | NOT_UP, false, false)]
        public void SomeDirectionsCanBeLeftOut(uint bits, bool isAcross, bool isUp)
        {
            // It sprays to the side here, so that a difference in height shows.
            Entity entity = stage.Add("spew", Vector3.Zero, "message", new SprayDigits
            {
                Speed = 99, Spread = 80, Bits = bits | FAST, Pause = 0, Loss = 1, Number = 10,
            }.ToString());
            entity.PutAt(Vector3.Zero, Vector3.Zero);
            stage.Sixtieths(31);
            Vector3[] ways = stage.Seen.Select(patch => ParticleStage.MiddleOf(patch))
                .Where(way => way.Length() > 100f).Select(Vector3.Normalize).ToArray();
            Assert.That(ways.Length, Is.GreaterThan(100));
            Assert.That(ways.Max(way => Math.Abs(way.Y)), isAcross ? Is.GreaterThan(0.4f) : Is.LessThan(0.05f));
            Assert.That(ways.Max(way => Math.Abs(way.Z)), isUp ? Is.GreaterThan(0.4f) : Is.LessThan(0.01f));
        }

        [Test]
        public void SomeScatterEvenlyOnEachAxis()
        {
            Vector3[] places = Many(new SprayDigits { Speed = 99, Bits = SCATTERS }, 61, 1);
            for (int axis = 0; axis < 2; axis++)
            {
                float[] parts = places.Select(place => axis == 0 ? place.X : place.Y).ToArray();
                Assert.That(parts.Min(), Is.InRange(-192.5f, -175f));
                Assert.That(parts.Max(), Is.InRange(174f, 192.5f));
                Assert.That(parts.Average(), Is.EqualTo(0f).Within(18f));
                Assert.That(parts.Average(Math.Abs), Is.EqualTo(96f).Within(10f));
            }

            Assert.That(places.Average(place => place.Z), Is.EqualTo(4f).Within(18f), "and up by four");
        }

        [Test]
        public void EachOfAScatteredBatchRisesTwiceAsFast()
        {
            stage.Spray(new SprayDigits { Number = 10, Most = 1, Pause = 0, Loss = 1, Bits = SCATTERS });
            stage.Sixtieths(121);
            float[] heights = stage.Seen.Select(patch => ParticleStage.MiddleOf(patch).Z).OrderBy(z => z).ToArray();
            Assert.That(heights.Length, Is.EqualTo(10));

            // 4 times 512, in two seconds, with up to 384 from its push.
            Assert.That(heights[9], Is.EqualTo(8192f).Within(385f));
            Assert.That(heights[8], Is.EqualTo(4096f).Within(385f));
            Assert.That(heights[7], Is.EqualTo(2048f).Within(385f));
            Assert.That(heights[0], Is.LessThan(420f));
        }

        [Test]
        public void ScatteredOnesFadeByChance()
        {
            // The loss is 0.8 less 0 to 9 times 0.05.
            stage.Spray(new SprayDigits { Alpha = 80, Loss = 80, Spread = 50, Number = 10, Most = 60, Pause = 0,
                Bits = SCATTERS });
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(600));
            float[] alphas = stage.Seen.Select(patch => patch.Color.W).ToArray();
            Assert.That(alphas.Min(), Is.InRange(0f, 0.05f));
            stage.Particles.EndSpray(stage.Level.Entities[1]);
            stage.Sixtieths(62);
            Assert.That(stage.Seen.Count, Is.InRange(230, 480), "some last longer than two seconds");
            stage.Sixtieths(80);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void WhatChanceTakesOffTheLossIsTenTimesAsMuchToo()
        {
            // The loss is 0.1 less 0 to 0.09, and that ten times.
            stage.Spray(new SprayDigits
            {
                Alpha = 99, Loss = 10, Spread = 10, Pause = 0, Number = 10, Most = 10, Bits = SCATTERS | FADES_FAST,
            });
            stage.Sixtieths(40);
            Assert.That(stage.Seen.Count, Is.EqualTo(100));
            Assert.That(stage.Seen.Max(patch => patch.Color.W), Is.InRange(0.9f, 0.96f));
            Assert.That(stage.Seen.Min(patch => patch.Color.W), Is.InRange(0.3f, 0.5f));
        }

        [Test]
        public void ThoseOfABurstFadeAlike()
        {
            stage.Spray(new SprayDigits
            {
                Loss = 20, Spread = 50, Speed = 10, Pause = 0, Number = 10, Most = 5, Bits = SCATTERS | TO_THE_FLOOR,
            });
            stage.Sixtieths(31);
            Assert.That(stage.Seen.Count, Is.EqualTo(50));
            Assert.That(stage.Seen.Select(patch => patch.Color.W), Is.All.EqualTo(0.7f).Within(0.01f));
        }

        [Test]
        public void OneThatGetsBrighterStays()
        {
            stage.Spray(new SprayDigits { Alpha = 50, Loss = 0, Spread = 99, Most = 40, Pause = 0, Bits = SCATTERS });
            stage.Sixtieths(200);
            Assert.That(stage.Seen.Count, Is.EqualTo(40));
            Assert.That(stage.Seen.Max(patch => patch.Color.W), Is.EqualTo(1f).Within(0.0001f), "at most");
        }

        [Test]
        public void ABurstGoesAllWaysOnceAndIsOver()
        {
            Entity entity = stage.Spray(new SprayDigits
            {
                Speed = 20, Number = 10, Most = 25, Pause = 0, Loss = 10, Bits = SCATTERS | TO_THE_FLOOR,
            });
            stage.Sixtieths(1);
            Assert.That(stage.Seen.Count, Is.EqualTo(250));
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(250));
            Vector3[] ways = stage.Seen.Select(patch => ParticleStage.MiddleOf(patch)).ToArray();
            Assert.That(ways.Select(way => way.Length()), Is.All.EqualTo(200f).Within(0.1f));
            Assert.That(ways.Average(way => way.Z), Is.EqualTo(0f).Within(20f));

            // As many go flat as steep.
            Assert.That(ways.Count(way => Math.Abs(way.Z) < 60f), Is.EqualTo(75).Within(26));
            Assert.That(ways.Count(way => Math.Abs(way.Z) > 140f), Is.EqualTo(75).Within(26));
            for (int index = 0; index < 15; index++)
            {
                stage.Particles.Spray(entity, "valve", new SprayDigits().ToString());
            }

            Assert.That(stage.Log, Is.Empty, "it is over, so there is room for fifteen");
        }

        [TestCase(TO_THE_FLOOR, false)]
        [TestCase(0u, true)]
        public void WeatherCanEndAtTheBottomOfItsBox(uint bits, bool isBelow)
        {
            // Its way is 15 in half a second.
            Entity entity = stage.Add("func_particle", new Vector3(0f, 0f, 1000f), "message", new SprayDigits
            {
                Speed = 40, Pause = 0, Loss = 1, Bits = bits,
            }.ToString());
            entity.Lowest = new Vector3(-10f, -10f, -5f);
            entity.Highest = new Vector3(10f, 10f, 10f);
            stage.Sixtieths(90);
            float lowest = stage.Seen.Min(patch => ParticleStage.MiddleOf(patch).Z);
            Assert.That(lowest, isBelow ? Is.LessThan(900f) : Is.InRange(994.9f, 998f));
            Assert.That(stage.Seen.Count, isBelow ? Is.EqualTo(90) : Is.EqualTo(30).Within(2));
        }

        // The chance is 1.05, 0.125 and 24.75 to each side, and it falls by 1.5 with as much chance.
        [TestCase(84, 1, 0.35f)]
        [TestCase(10, 1, 0.04f)]
        [TestCase(20, 99, 0.65f)]
        public void WhatFallsFastFallsSlantwiseToo(int speed, int spread, float slant)
        {
            Entity entity = stage.Add("func_particle", Vector3.Zero, "message", new SprayDigits
            {
                Speed = speed, Spread = spread, Bits = FAST, Pause = 0, Loss = 1, Number = 10,
            }.ToString());
            entity.Lowest = entity.Highest = Vector3.Zero;
            stage.Sixtieths(61);
            Vector3[] ways = stage.Seen.Select(patch => ParticleStage.MiddleOf(patch))
                .Where(way => way.Length() > speed).ToArray();
            Assert.That(ways.Length, Is.GreaterThan(400));

            float nearly = slant * 0.15f;
            Assert.That(
                ways.Average(way => Math.Abs(way.X) / new Vector2(way.X, way.Z).Length()),
                Is.EqualTo(slant).Within(nearly));
            Assert.That(
                ways.Average(way => Math.Abs(way.Y) / new Vector2(way.Y, way.Z).Length()),
                Is.EqualTo(slant).Within(nearly));
        }

        // The alpha after half a second.
        [TestCase(80, 80, 0u, 0.4f)]
        [TestCase(80, 10, FADES_FAST, 0.3f)]
        [TestCase(80, 0, 0u, 0.8f)]
        public void ItFades(int alpha, int loss, uint bits, float expected)
        {
            stage.Spray(new SprayDigits { Alpha = alpha, Loss = loss, Most = 1, Pause = 0, Bits = bits });
            stage.Sixtieths(31);
            Assert.That(stage.Only.Color.W, Is.EqualTo(expected).Within(0.005f));
        }

        [Test]
        public void ItIsWhereItWasLetOutHoweverTheEntityMoves()
        {
            Entity entity = stage.Spray(new SprayDigits { Pause = 100, Loss = 1 });
            stage.Sixtieths(7);
            entity.PutAt(new Vector3(0f, 90f, 0f), Vector3.Zero);
            stage.Sixtieths(6);
            Assert.That(
                stage.Seen.Select(patch => MathF.Round(ParticleStage.MiddleOf(patch).Y)),
                Is.EquivalentTo(new[] { 0f, 90f }));
        }

        // The places of about a thousand after so many sixtieths of a second. All come out in the first.
        private Vector3[] Many(SprayDigits digits, int sixtieths, int number = 10)
        {
            digits.Number = number;
            digits.Most = 1;
            digits.Pause = 0;
            digits.Loss = 1;
            for (int index = 0; index < 1000 / number; index++)
            {
                Entity entity = stage.Add("prop_pipe", Vector3.Zero);
                stage.Particles.Spray(entity, "valve", digits.ToString());
            }

            stage.Sixtieths(sixtieths);
            Assert.That(stage.Seen.Count, Is.EqualTo(1000));
            return stage.Seen.Select(patch => ParticleStage.MiddleOf(patch)).ToArray();
        }
    }
}
