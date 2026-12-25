using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What is written wrong, or asked at a time when nobody expects it, does no harm.</summary>
    public sealed class ParticleBrokenTests
    {
        private static readonly string[] STEADY = { "generator : a", "flow : 1000 : 0 : 50", "alpha : 500 : 0 : 255" };

        private ParticleStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ParticleStage();
            stage.Files.AddScript("smoke", STEADY);
        }

        [TestCase("np", "")]
        [TestCase("np", ",,,,")]
        [TestCase("np", "x, 0, null, 0, ")]
        [TestCase("npsimple", "")]
        public void WordsThatSayNothing(string key, string value)
        {
            stage.Add("prop_lamp", Vector3.Zero, key, value);
            Assert.DoesNotThrow(() => stage.Pass(0.105f));
            Assert.That(stage.Seen, Is.Empty);
        }

        [TestCase("abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz")]
        [TestCase("                                                      ")]
        [TestCase("-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1-1")]
        public void ARowWithoutDigits(string digits)
        {
            stage.Add("spew", Vector3.Zero, "message", digits);
            stage.Add("func_particle", Vector3.Zero, "message", digits);
            stage.Particles.Spray(stage.Level.Entities[1], "valve", digits);
            Assert.DoesNotThrow(() => stage.Sixtieths(60));
        }

        [Test]
        public void WithoutTheTableNoSprayIsSeen()
        {
            stage.Pictures.Sprites = Array.Empty<string>();
            stage.Spray(new SprayDigits { Picture = 3 });
            Assert.DoesNotThrow(() => stage.Sixtieths(5));
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void AFigureWhoseModelIsMissing()
        {
            Entity entity = stage.Add("prop_lamp", Vector3.Zero, "np", "1, 0, hand, 0, smoke");
            entity.Look.Model = "models/lost.md2";
            Assert.DoesNotThrow(() => stage.Pass(0.105f));
            Assert.That(stage.Seen.Count, Is.EqualTo(5));
        }

        [Test]
        public void WithoutALevelNothingHappens()
        {
            var patches = new List<Overdue.Showing.Patch>();
            Assert.DoesNotThrow(() => stage.Part.Frame(stage.Eye, patches));
            Assert.DoesNotThrow(() => stage.Part.Leave());
            Assert.That(patches, Is.Empty);
        }

        [Test]
        public void WhatIsEndedAndWasNeverThere()
        {
            Entity entity = stage.Add("prop_lamp", Vector3.Zero);
            Assert.DoesNotThrow(() =>
            {
                stage.Particles.Stop(entity, 4);
                stage.Particles.Stop(entity);
                stage.Particles.Hurry(entity, 4, 1f);
                stage.Particles.EndSpray(entity, "valve");
                stage.Particles.EndSpray(entity);
                stage.Pass(0.105f);
            });
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void SomebodyWhoLeavesWithAllThatIsOnHim()
        {
            Entity entity = stage.Stream(STEADY);
            stage.Particles.Spray(entity, "valve", new SprayDigits { Pause = 0 }.ToString());
            stage.Pass(0.2f);
            stage.Level.Remove(entity);
            Assert.DoesNotThrow(() =>
            {
                stage.Frame(0.01f);
                stage.Particles.Stop(entity);
                stage.Particles.EndSpray(entity);
                stage.Pass(1.5f);
            });
            Assert.That(stage.Seen, Is.Empty);
        }
    }
}
