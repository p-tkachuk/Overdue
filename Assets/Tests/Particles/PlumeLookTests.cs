using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a particle of a script looks like.</summary>
    public sealed class PlumeLookTests
    {
        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage();

        [Test]
        public void RowsGoEvenlyFromOneToTheOther()
        {
            stage.Stream(One(
                "alpha : 100 : 0 : 200", "alpha : 300 : 0 : 100", "color : 0 : 0 : 0xFF0000",
                "color : 400 : 0 : 0x0033FF", "radius : 200 : 0 : 2", "radius : 1000 : 0 : 10"));
            AssertLooks(0.05f, 200f, 224f, 6f, 32f, 2f);
            AssertLooks(0.2f, 151f, 128f, 26f, 128f, 2f);
            AssertLooks(0.6f, 100f, 0f, 51f, 255f, 6f);
        }

        [Test]
        public void AnAlphaAndAColorAreWholeNumbersAndWhatFallsStaysOneBehind()
        {
            stage.Stream(One("alpha : 0 : 0 : 10", "alpha : 1000 : 0 : 0", "color : 0 : 0 : 0x000A64",
                "color : 1000 : 0 : 0x0A0064"));
            AssertLooks(0.03f, 10f, 0f, 10f, 100f, 1f, 0.01f);
            AssertLooks(0.64f, 5f, 6f, 5f, 100f, 1f, 0.01f);
            AssertLooks(0.66f, 4f, 7f, 4f, 100f, 1f, 0.01f);
        }

        [Test]
        public void WithoutRowsItIsWhiteAndOneUnitLarge()
        {
            stage.Stream(One("texture : 1000 : 0 : 0 : 0 : 1 : 1"));
            AssertLooks(0.1f, 255f, 255f, 255f, 255f, 1f);
            Assert.That(ParticleStage.PartsOf(stage.Only), Is.EqualTo("0 0, 1 0, 1 1, 0 1"));
        }

        [Test]
        public void TwoRowsAtTheSameTimeAreAJump()
        {
            stage.Stream(One(
                "radius : 0 : 0 : 2", "radius : 495 : 0 : 2", "radius : 495 : 0 : 8", "radius : 1000 : 0 : 8"));
            stage.Pass(0.49f);
            Assert.That(ParticleStage.SizeOf(stage.Only), Is.EqualTo(2f).Within(0.01f));
            stage.Pass(0.02f);
            Assert.That(ParticleStage.SizeOf(stage.Only), Is.EqualTo(8f).Within(0.01f));
        }

        [Test]
        public void APartOfThePictureStaysUntilTheNext()
        {
            stage.Stream(One(
                "texture : 0 : 0 : 0 : 0 : 0.5 : 0.25", "texture : 495 : 0 : 0.5 : 0.25 : 2 : -1",
                "alpha : 1000 : 0 : 255"));
            stage.Pass(0.48f);
            Assert.That(ParticleStage.PartsOf(stage.Only), Is.EqualTo("0 0, 0.5 0, 0.5 0.25, 0 0.25"));
            stage.Pass(0.03f);
            Assert.That(ParticleStage.PartsOf(stage.Only), Is.EqualTo("0.5 0.25, 2 0.25, 2 -1, 0.5 -1"));
        }

        [TestCase(0f, 0f, 0f, "0 -1 0", "0 0 1")]
        [TestCase(0f, 90f, 0f, "1 0 0", "0 0 1")]
        [TestCase(90f, 0f, 0f, "0 -1 0", "1 0 0")]
        [TestCase(0f, 0f, 90f, "0 0 -1", "0 -1 0")]
        public void ItIsTurnedToTheEye(float pitch, float yaw, float roll, string right, string up)
        {
            stage.Eye = new Eye(new Vector3(5f, 6f, 700f), new Vector3(pitch, yaw, roll), 90f);
            stage.Stream(One("alpha : 1000 : 0 : 255", "radius : 0 : 0 : 3"));
            stage.Pass(0.1f);
            AssertSquare(right, up, 3f);
        }

        [TestCase(1, 0f, 0f, 1f, "1 0 0", "0 1 0")]
        [TestCase(1, 1f, 0f, 0f, "1 0 0", "0 1 0")]
        [TestCase(2, 1f, 0f, 0f, "0 -1 0", "0 0 -1")]
        [TestCase(2, 0f, 1f, 0f, "1 0 0", "0 0 -1")]
        [TestCase(2, 3f, 0f, 4f, "0 -1 0", "0.8 0 -0.6")]
        [TestCase(2, 0f, 0f, 1f, "1 0 0", "0 1 0")]
        [TestCase(2, 0f, 0f, -1f, "1 0 0", "0 -1 0")]
        [TestCase(3, 1f, 0f, 0f, "0 -1 0", "0 0 1")]
        [TestCase(3, 0f, 1f, 0f, "0 -1 0", "0 0 1")]
        [TestCase(3, 0f, 0f, 1f, "0 -1 0", "0 0 1")]
        [TestCase(4, 0f, 0f, 1f, "0 -1 0", "0 0 1")]
        [TestCase(4, 0f, 1f, 0f, "0 0 1", "0 1 0")]
        [TestCase(4, 1f, 1f, 0f, "0 0 1", "0.707 0.707 0")]
        [TestCase(5, 1f, 0f, 0f, "0 1 0", "1 0 0")]
        [TestCase(5, 0f, 1f, 0f, "-1 0 0", "0 1 0")]
        public void OthersAreTurnedByTheWayItComesOut(int how, float x, float y, float z, string right, string up)
        {
            ShowOneThatComesOut(how, new Vector3(x, y, z));
            AssertSquare(right, up, 3f);
        }

        // It does not go by the way that it comes out. The last eye looks up and is rolled, so its right leans to X.
        [TestCase(30f, 90f, 0f, "1 0 0")]
        [TestCase(0f, 90f, 60f, "1 0 0")]
        [TestCase(-80f, 180f, 20f, "-0.3374 0.9414 0")]
        public void AnUprightOneTurnsWithTheEye(float pitch, float yaw, float roll, string right)
        {
            stage.Eye = new Eye(new Vector3(5f, 6f, 700f), new Vector3(pitch, yaw, roll), 90f);
            ShowOneThatComesOut(3, Vector3.UnitX);
            AssertSquare(right, "0 0 1", 3f);
        }

        [TestCase(5, 0f, 0f, 1f)]
        [TestCase(5, 0f, 0f, -1f)]
        [TestCase(4, 1f, 0f, 0f)]
        [TestCase(4, -1f, 0f, 0f)]
        public void WhatHasNoBroadSideIsNotSeen(int how, float x, float y, float z)
        {
            ShowOneThatComesOut(how, new Vector3(x, y, z));
            Assert.That(stage.Seen.Select(patch => ParticleStage.SizeOf(patch)), Is.All.LessThan(0.001f));
        }

        [Test]
        public void ARadiusBelowZeroStandsOnItsHead()
        {
            stage.Stream(One("radius : 0 : 0 : -3", "radius : 1000 : 0 : -3"));
            stage.Pass(0.1f);
            AssertSquare("0 1 0", "0 0 -1", 3f);
        }

        [TestCase("genflicker : 30 : 0", 70)]
        [TestCase("genflicker : 94 : 0", 6)]
        [TestCase("genflicker : 100 : 0", 0)]
        [TestCase("genflicker : 0 : 0", 100)]
        [TestCase("genflicker : 0 : 1", 100)]
        public void SomeFlickerEachByItself(string line, int percent)
        {
            stage.Stream(Hundred(line));
            stage.Pass(0.2f);
            int seen = 0;
            stage.Pass(1f, 0.01f, () => seen += stage.Seen.Count);
            Assert.That(seen / 100f, Is.EqualTo(percent).Within(2f));
        }

        [Test]
        public void OthersFlickerAllTogether()
        {
            stage.Stream(Hundred("genflicker : 30 : 1"));
            stage.Pass(0.2f);
            var counts = new List<int>();
            stage.Pass(5f, 0.01f, () => counts.Add(stage.Seen.Count));
            Assert.That(counts.Distinct(), Is.EquivalentTo(new[] { 0, 100 }));
            Assert.That(counts.Count(count => count == 0), Is.EqualTo(150).Within(50), "frames without any");
        }

        [Test]
        public void WhatHasJustBegunFlickersToo()
        {
            // Each lives for one frame only.
            stage.Stream("generator : a", "genflicker : 50 : 1", "flow : 1000 : 0 : 1000", "alpha : 10 : 0 : 255");
            int empty = 0;
            stage.Pass(3f, 0.01f, () => empty += stage.Seen.Count == 0 ? 1 : 0);
            Assert.That(empty, Is.EqualTo(150).Within(45));
        }

        [Test]
        public void TheYoungestComesFirst()
        {
            stage.Stream(
                "generator : a", "flow : 1000 : 0 : 20", "alpha : 1000 : 0 : 255", "radius : 0 : 0 : 1",
                "radius : 1000 : 0 : 11", "gentexture : particles/first",
                "generator : b", "flow : 1000 : 0 : 20", "alpha : 1000 : 0 : 255", "radius : 0 : 0 : 1",
                "radius : 1000 : 0 : 11", "gentexture : particles/second");
            stage.Pass(0.99f);
            float[] sizes = stage.Seen.Select(one => ParticleStage.SizeOf(one)).ToArray();
            int half = sizes.Length / 2;
            Assert.That(half, Is.EqualTo(19));
            Assert.That(sizes.Take(half), Is.Ordered);
            Assert.That(sizes.Skip(half), Is.Ordered);
            Assert.That(
                stage.Seen.Select(one => one.Paint.Picture == stage.Pictures["particles/first"]),
                Is.EqualTo(Enumerable.Range(0, half * 2).Select(index => index < half)));
        }

        [Test]
        public void WhatHasBegunInAFrameComesAfterTheOthers()
        {
            stage.Stream(
                "generator : a", "flow : 1000 : 0 : 100", "alpha : 1000 : 0 : 255", "radius : 0 : 0 : 1",
                "radius : 1000 : 0 : 11");
            stage.Pass(0.2f, 0.05f);
            float[] sizes = stage.Seen.Select(one => ParticleStage.SizeOf(one)).ToArray();
            Assert.That(sizes.Length, Is.EqualTo(20));
            Assert.That(sizes.Take(15), Is.Ordered, "the youngest first");
            Assert.That(sizes.Skip(15), Is.Ordered.Descending, "the five new ones, the oldest first");
            Assert.That(sizes[15], Is.LessThan(sizes[0]));
        }

        // A hundred that are there for nine seconds, from a generator that has not finished before.
        private static string[] Hundred(string line) => new[]
        {
            "generator : a", line, "burst : 0 : 0 : 100", "flow : 9000 : 0 : 0", "alpha : 9000 : 0 : 255",
        };

        private void ShowOneThatComesOut(int how, Vector3 way)
        {
            stage.Files.AddScript("smoke", One("alpha : 1000 : 0 : 255", "radius : 0 : 0 : 3", $"gennorm : {how}"));
            Entity entity = stage.Add("prop_pipe", Vector3.Zero);
            stage.Models.Add("pipe", new SpottedModel().With("end", Vector3.Zero, way));
            entity.Look.Model = "pipe";
            stage.Particles.Start(entity, new Plume("smoke", "end"));
            stage.Pass(0.1f);
        }

        // A generator that lets a single particle out as it begins.
        private static string[] One(params string[] lines) => new[]
        {
            "generator : a", "genloop : 1", "burst : 0 : 0 : 1", "flow : 10 : 0 : 0",
        }.Concat(lines).ToArray();

        // The colours and the alpha are from 0 to 255.
        private void AssertLooks(
            float now, float alpha, float red, float green, float blue, float size, float nearly = 1.5f)
        {
            stage.Pass(now - (float)stage.Clock.Now);
            Vector4 color = stage.Only.Color * 255f;
            Assert.That(color.W, Is.EqualTo(alpha).Within(nearly), "alpha");
            Assert.That(color.X, Is.EqualTo(red).Within(nearly), "red");
            Assert.That(color.Y, Is.EqualTo(green).Within(nearly), "green");
            Assert.That(color.Z, Is.EqualTo(blue).Within(nearly), "blue");
            Assert.That(ParticleStage.SizeOf(stage.Only), Is.EqualTo(size).Within(0.03f), "size");
        }

        private void AssertSquare(string right, string up, float size)
        {
            Patch patch = stage.Only;
            Vector3 toRight = VectorOf(right) * size, toTop = VectorOf(up) * size;
            ParticleStage.AssertNear(patch.First.Place, toTop - toRight);
            ParticleStage.AssertNear(patch.Second.Place, toTop + toRight);
            ParticleStage.AssertNear(patch.Third.Place, toRight - toTop);
            ParticleStage.AssertNear(patch.Fourth.Place, -toRight - toTop);
        }

        private static Vector3 VectorOf(string text)
        {
            float[] numbers = text.Split(' ')
                .Select(one => float.Parse(one, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(numbers[0], numbers[1], numbers[2]);
        }
    }
}
