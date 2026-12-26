using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How a script is written, and what is broken.</summary>
    public sealed class ParticleScriptTests
    {
        private const string FLOW = "flow : 1000 : 0 : 50";
        private const string LIFE = "alpha : 500 : 0 : 255";

        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage();

        [Test]
        public void BlanksAndRemarksAndEmptyLinesSayNothing()
        {
            stage.Files.AddText(
                "particles/smoke.apd",
                "APD1\n# made by hand\n\n  generator:a  \n\tflow  :1000:0:  50\n#radius : 0 : 0 : 9\nalpha:500 : 0:0xFF\n");
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            stage.Pass(0.105f);
            Assert.That(stage.Seen.Count, Is.EqualTo(5));
            Assert.That(ParticleStage.SizeOf(stage.Seen[0]), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void EachGeneratorHasItsOwn()
        {
            stage.Stream(
                "generator : a", FLOW, LIFE, "gentexture : particles/one", "radius : 0 : 0 : 2",
                "generator : a", FLOW, LIFE, "gentexture : particles/two", "radius : 0 : 0 : 3");
            stage.Pass(0.105f);
            Assert.That(stage.Seen.Count, Is.EqualTo(10));
            Assert.That(SizesOf("particles/one"), Is.EqualTo(new[] { 2f }));
            Assert.That(SizesOf("particles/two"), Is.EqualTo(new[] { 3f }));
        }

        [TestCase("genblend : 0x0302 : 0x0303", PatchBlend.Mixes, PatchDepth.InFront)]
        [TestCase("genblend : 770 : 771", PatchBlend.Mixes, PatchDepth.InFront)]
        [TestCase("gendepth : 0 : 0x0203", PatchBlend.Adds, PatchDepth.Before)]
        [TestCase("gendepth : 0 : 0x204", PatchBlend.Adds, PatchDepth.Behind)]
        [TestCase("gendepth : 0 : 0x207", PatchBlend.Adds, PatchDepth.Always)]
        [TestCase("genloop : 0", PatchBlend.Adds, PatchDepth.InFront)]
        public void ItSaysHowItIsDrawn(string line, PatchBlend blend, PatchDepth depth)
        {
            stage.Stream("generator : a", line, FLOW, LIFE);
            stage.Pass(0.105f);
            PatchPaint paint = stage.Seen[0].Paint;
            Assert.That(paint.Blend, Is.EqualTo(blend));
            Assert.That(paint.Depth, Is.EqualTo(depth));
            Assert.That(paint.IsRepeated, Is.False);
            Assert.That(paint.Picture, Is.SameAs(stage.Pictures["particles/_default.png"]));
        }

        [Test]
        public void AllOfAGeneratorHaveTheSamePaint()
        {
            Entity entity = stage.Stream("generator : a", FLOW, LIFE);
            stage.Particles.Start(stage.Add("prop_lamp", Vector3.UnitX), new Plume("smoke"));
            stage.Pass(0.105f);
            PatchPaint first = stage.Seen[0].Paint;
            stage.Pass(0.5f);
            stage.Particles.Start(entity, new Plume("smoke"));
            stage.Pass(0.105f);
            Assert.That(stage.Seen.Count, Is.GreaterThan(20));
            Assert.That(stage.Seen.All(patch => patch.Paint == first));
        }

        [Test]
        public void WithoutItsPictureItIsNotSeenButRuns()
        {
            stage.Pictures.Remove("particles/lost");
            Entity entity = stage.Stream(
                "generator : a", "gentexture : particles/lost", "genloop : 1", "flow : 100 : 0 : 50", LIFE,
                "generator : b", "genloop : 1", "flow : 100 : 0 : 50", LIFE);
            stage.Pass(0.105f);
            Assert.That(stage.Seen.Count, Is.EqualTo(5), "the other one is");
            stage.Pass(0.4f);
            Assert.That(entity.Plumes, Is.Not.Empty);
            stage.Pass(0.2f);
            Assert.That(entity.Plumes, Is.Empty);
        }

        [TestCase("gensparkle : 1")]
        [TestCase("sparkle : 0 : 0 : 1")]
        [TestCase("alpha : 500")]
        [TestCase("initvel : 0 : 0 : 10")]
        [TestCase("genaccel : 0 : 0")]
        [TestCase("flow : 1000 : 0 : -1")]
        [TestCase("burst : 0 : 0 : 0")]
        public void WhatIsWrongInOneLineBreaksItAll(string line)
        {
            Entity entity = stage.Stream("generator : a", FLOW, LIFE, line);
            stage.Pass(0.105f);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(entity.Plumes.Count, Is.EqualTo(1));
            Assert.That(stage.Log.Count, Is.EqualTo(1));
            Assert.That(stage.Log[0], Does.Contain("smoke"));
        }

        [TestCase("APD2\ngenerator : a\nflow : 1000 : 0 : 50\nalpha : 500 : 0 : 255\n")]
        [TestCase("APD1\nflow : 1000 : 0 : 50\ngenerator : a\nflow : 1000 : 0 : 50\nalpha : 500 : 0 : 255\n")]
        [TestCase("")]
        public void ItBeginsWithItsLettersAndAGenerator(string text)
        {
            stage.Files.AddText("particles/smoke.apd", text);
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            stage.Pass(0.105f);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(stage.Log.Count, Is.EqualTo(1));
        }

        private float[] SizesOf(string picture) => stage.Seen
            .Where(patch => patch.Paint.Picture == stage.Pictures[picture])
            .Select(patch => (float)System.Math.Round(ParticleStage.SizeOf(patch), 3)).Distinct().ToArray();
    }
}
