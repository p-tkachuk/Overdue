using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How particles of a script fly, turn and end.</summary>
    public sealed class ParticleFlightTests
    {
        private const string LASTING = "alpha : 10000 : 0 : 255";

        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage(5);

        [TestCase(30f, 30f)]
        [TestCase(0f, 0f)]
        [TestCase(90f, 90f)]
        [TestCase(20f, 60f)]
        [TestCase(0f, 180f)]
        public void TheAnglesAreThoseToTheDirection(float from, float to)
        {
            Vector3[] ways = Burst(1000, $"angle : 0 : 0 : {from} : {to}", "initvel : 0 : 0 : 100 : 100");
            double[] angles = ways.Select(way => Math.Acos(Math.Clamp(way.Z, -1f, 1f)) * 180.0 / Math.PI).ToArray();
            Assert.That(angles.Min(), Is.GreaterThan(from - 0.5));
            Assert.That(angles.Max(), Is.LessThan(to + 0.5));
            double low = Math.Cos(to * Math.PI / 180.0), high = Math.Cos(from * Math.PI / 180.0);
            Assert.That(ways.Average(way => way.Z), Is.EqualTo((low + high) / 2.0).Within(0.06), "even by its cosine");
        }

        [Test]
        public void WithoutAnglesTheyGoAllWays()
        {
            Vector3[] ways = Burst(2000, "initvel : 0 : 0 : 100 : 100");
            for (int axis = 0; axis < 3; axis++)
            {
                float[] parts = ways.Select(way => axis == 0 ? way.X : axis == 1 ? way.Y : way.Z).ToArray();
                Assert.That(parts.Average(), Is.EqualTo(0f).Within(0.07f));
                Assert.That(parts.Average(Math.Abs), Is.EqualTo(0.5f).Within(0.05f));
            }
        }

        [Test]
        public void AFlatRingIsEvenAllRound()
        {
            Vector3[] ways = Burst(1000, "angle : 0 : 0 : 90 : 90", "initvel : 0 : 0 : 100 : 100");
            for (int quarter = 0; quarter < 4; quarter++)
            {
                int inside = ways.Count(way => way.X >= 0f == quarter < 2 && way.Y >= 0f == (quarter % 2 == 0));
                Assert.That(inside, Is.EqualTo(250).Within(60));
            }
        }

        [Test]
        public void SpeedsAreEvenBetweenBothAndOneBelowZeroGoesBack()
        {
            stage.Stream(
                "generator : a", "genloop : 1", "burst : 0 : 0 : 1000", "flow : 5000 : 0 : 0", LASTING,
                "angle : 0 : 0 : 0 : 0", "initvel : 0 : 0 : -100 : 300");
            stage.Pass(1f);
            float[] heights = stage.Seen.Select(one => ParticleStage.MiddleOf(one).Z).ToArray();
            Assert.That(heights.Min(), Is.InRange(-100.1f, -90f));
            Assert.That(heights.Max(), Is.InRange(290f, 300.1f));
            Assert.That(heights.Average(), Is.EqualTo(100f).Within(12f));
        }

        [Test]
        public void AnglesAndSpeedsGoByTheTimeOfTheGenerator()
        {
            stage.Stream(
                "generator : a", "burst : 495 : 0 : 1", LASTING, "angle : 0 : 0 : 0 : 0", "angle : 990 : 0 : 60 : 60",
                "initvel : 0 : 0 : 0 : 0", "initvel : 990 : 0 : 200 : 200");
            stage.Pass(0.99f);
            Vector3 place = ParticleStage.MiddleOf(stage.Only);
            Assert.That(place.Length(), Is.EqualTo(49.5f).Within(1.1f));
            Assert.That(Vector3.Normalize(place).Z, Is.EqualTo(0.866f).Within(0.01f));
        }

        [TestCase(0.01f)]
        [TestCase(0.1f)]
        public void ItIsPulled(float frame)
        {
            // Up with 100, down with 100 a second each second, and to the side with 40.
            stage.Stream(Up("genaccel : 40 : 0 : -100"));
            stage.Pass(2f, frame);
            ParticleStage.AssertNear(PlaceAt(), new Vector3(80f, 0f, 0f), 0.5f);
        }

        [TestCase(0.01f)]
        [TestCase(0.1f)]
        public void TheAirHoldsIt(float frame)
        {
            stage.Stream(Up("genresist : 2"));
            stage.Pass(1f, frame);
            Assert.That(PlaceAt().Z, Is.EqualTo(43.23f).Within(0.1f));
            stage.Pass(4f, frame);
            Assert.That(PlaceAt().Z, Is.EqualTo(50f).Within(0.1f), "it gets no further");
        }

        [Test]
        public void WhatIsPulledThroughAirFallsEvenly()
        {
            stage.Stream(Up("genresist : 2", "genaccel : 0 : 0 : -100"));
            stage.Pass(1f);
            Assert.That(PlaceAt().Z, Is.EqualTo(14.85f).Within(0.3f));
            stage.Pass(4f);
            float before = PlaceAt().Z;
            stage.Pass(1f);
            Assert.That(PlaceAt().Z - before, Is.EqualTo(-50f).Within(0.1f));
        }

        [TestCase("genvol : 1 : 1 : 0 : 0", 1f, 1f, 0f)]
        [TestCase("genvol : 0 : 0 : 1", 0f, 0f, 1f)]
        [TestCase("genvol : 1 : 1 : 1 : 1", 1f, 1f, 1f)]
        public void TheyCanBeginAnywhereInTheBox(string line, float x, float y, float z)
        {
            var kind = new EntityKind(
                "prop_pool", default, lowest: new Vector3(-10f, -20f, 0f), highest: new Vector3(30f, 20f, 50f));
            Entity entity = stage.Add("prop_pool", kind, new Vector3(1000f, 0f, 0f));
            entity.Look.Scale = new Vector3(2f, 1f, 1f);
            entity.PutAt(entity.Place, new Vector3(0f, 90f, 0f));
            stage.Files.AddScript("mist", "generator : a", line, "burst : 0 : 0 : 500", "flow : 9000 : 0 : 0", LASTING);
            stage.Particles.Start(entity, new Plume("mist"));
            stage.Pass(0.01f);
            Vector3[] places = stage.Seen.Select(one => ParticleStage.MiddleOf(one) - entity.Place).ToArray();
            Vector3 lowest = places.Aggregate(Vector3.Min), highest = places.Aggregate(Vector3.Max);
            ParticleStage.AssertNear(lowest, new Vector3(-20f * x, -20f * y, 0f), 1.5f);
            ParticleStage.AssertNear(highest, new Vector3(60f * x, 20f * y, 50f * z), 1.5f);
        }

        [Test]
        public void ItIsGoneWhenItsLifeIsOver()
        {
            stage.Stream(
                "generator : a", "genloop : 1", "burst : 0 : 0 : 1", "flow : 100 : 0 : 0", "alpha : 200 : 0 : 255",
                "radius : 505 : 0 : 4", "color : 300 : 0 : 0xFFFFFF");
            Assert.That(stage.Pass(0.5f).Count, Is.EqualTo(1));
            Assert.That(stage.Pass(0.01f).Count, Is.Zero);
        }

        [Test]
        public void SomeLiveFaster()
        {
            // Between 1 and 1/3 of a second, and their sizes go by it.
            stage.Stream(
                "generator : a", "genloop : 1", "genvartime : 2", "genrotate : 0.5 : 0.5 : 0", "burst : 0 : 0 : 1000",
                "flow : 100 : 0 : 0",
                "radius : 0 : 0 : 0", "radius : 1000 : 0 : 10", "angle : 0 : 0 : 0 : 0", "initvel : 0 : 0 : 50 : 50");
            stage.Pass(0.2f);
            float[] sizes = stage.Seen.Select(one => ParticleStage.SizeOf(one)).ToArray();
            Assert.That(sizes.Min(), Is.InRange(1.98f, 2.2f));
            Assert.That(sizes.Max(), Is.InRange(5.8f, 6.02f));
            Assert.That(sizes.Average(), Is.EqualTo(4f).Within(0.15f));
            Assert.That(
                stage.Seen.Select(one => ParticleStage.RightOf(one).Z),
                Is.All.EqualTo(-MathF.Sin(0.2f * MathF.PI)).Within(0.02f), "they turn alike");
            Assert.That(stage.Seen.Select(one => ParticleStage.MiddleOf(one).Z), Is.All.EqualTo(10f).Within(0.1f));
            stage.Pass(0.12f);
            Assert.That(stage.Seen.Count, Is.EqualTo(1000));
            stage.Pass(0.18f);
            Assert.That(stage.Seen.Count, Is.EqualTo(500).Within(60), "with 2 it ends after half a second");
            stage.Pass(0.51f);
            Assert.That(stage.Seen, Is.Empty);
        }

        [TestCase("genrotate : 0.25 : 0.25 : 0", 0.5f, -45f, -45f)]
        [TestCase("genrotate : -0.25 : -0.25 : 0", 0.5f, 45f, 45f)]
        [TestCase("genrotate : 0.1 : 0.3 : 0", 1f, -108f, -36f)]
        [TestCase("genrotate : 0 : 0 : 1", 1f, -180f, 180f)]
        public void TheyTurnWithTheClock(string line, float seconds, float least, float most)
        {
            stage.Stream(
                "generator : a", "genloop : 1", line, "burst : 0 : 0 : 300", "flow : 100 : 0 : 0", LASTING);
            stage.Pass(seconds);

            // As it is seen here, right is where Y gets less and up is Z. Against the clock counts as more than 0.
            float[] turns = stage.Seen.Select(one => ParticleStage.RightOf(one))
                .Select(right => MathF.Atan2(right.Z, -right.Y) * 180f / MathF.PI).ToArray();
            float nearly = 0.6f + (most - least) * 0.03f;
            Assert.That(turns.Min(), Is.EqualTo(least).Within(nearly));
            Assert.That(turns.Max(), Is.EqualTo(most).Within(nearly));
        }

        // One that goes up with 100 units a second.
        private static string[] Up(params string[] lines) => new[]
        {
            "generator : a", "genloop : 1", "burst : 0 : 0 : 1", "flow : 100 : 0 : 0", LASTING,
            "angle : 0 : 0 : 0 : 0", "initvel : 0 : 0 : 100 : 100",
        }.Concat(lines).ToArray();

        private Vector3 PlaceAt() => ParticleStage.MiddleOf(stage.Only);

        // The ways that a burst goes, each 1 long.
        private Vector3[] Burst(int count, params string[] lines)
        {
            stage.Stream(new List<string>(lines)
            {
                $"burst : 0 : 0 : {count}", "genloop : 1", "flow : 5000 : 0 : 0", LASTING,
            }.Prepend("generator : a").ToArray());
            stage.Pass(1f);
            Assert.That(stage.Seen.Count, Is.EqualTo(count));
            Vector3[] places = stage.Seen.Select(one => ParticleStage.MiddleOf(one)).ToArray();
            Assert.That(places.Select(place => place.Length()), Is.All.EqualTo(100f).Within(0.2f));
            return places.Select(Vector3.Normalize).ToArray();
        }
    }
}
