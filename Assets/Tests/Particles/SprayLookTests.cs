using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What the particles of a spray look like.</summary>
    public sealed class SprayLookTests
    {
        private const uint GROWS_AS_IT_FADES = 0x4;
        private const uint STRIP = 0x10;
        private const uint ADDS = 0x20;
        private const uint CHANGES_COLOR = 0x40;
        private const uint GROWS = 0x100;
        private const uint SHRINKS = 0x200;
        private const uint QUARTERS = 0x400;
        private const uint ROLLS = 0x800;
        private const uint IS_OPAQUE = 0x4000;
        private const uint FLAT = 0x2000000;

        private const string MIRRORED = "0 0, 0 1, 1 1, 1 0";

        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage(4);

        [TestCase(0, "drops/dot.tga")]
        [TestCase(1, "drops/ring.bmp")]
        [TestCase(2, "drops/many/star00.tga")]
        [TestCase(3, "drops/many/star01.tga")]
        [TestCase(25, "drops/many/star23.tga")]
        public void ItsPictureIsInATable(int number, string expected)
        {
            stage.Spray(One(0, new SprayDigits { Picture = number }));
            stage.Sixtieths(1);
            PatchPaint paint = stage.Only.Paint;
            Assert.That(paint.Picture, Is.SameAs(stage.Pictures[expected]));
            Assert.That(paint.Blend, Is.EqualTo(PatchBlend.Mixes));
            Assert.That(paint.Depth, Is.EqualTo(PatchDepth.Before));
            Assert.That(paint.IsRepeated, Is.True);
            Assert.That(stage.Only.At, Is.Null, "it is not sorted");
            Assert.That(ParticleStage.PartsOf(stage.Only), Is.EqualTo("0 0, 1 0, 1 1, 0 1"));
        }

        [Test]
        public void OneBitHasItAdded()
        {
            stage.Spray(One(ADDS));
            stage.Sixtieths(1);
            Assert.That(stage.Only.Paint.Blend, Is.EqualTo(PatchBlend.Adds));
        }

        [Test]
        public void WithoutItsPictureASprayIsNotSeen()
        {
            stage.Pictures.Remove("drops/ring.bmp");
            stage.Spray(One(0, new SprayDigits { Picture = 1 }));
            stage.Sixtieths(3);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void ItHasTheFirstColorAndIsTurnedToTheEye()
        {
            stage.Eye = new Eye(new Vector3(0f, -900f, 0f), new Vector3(0f, 90f, 0f), 90f);
            stage.Spray(One(0, new SprayDigits { Red = 10, Green = 50, Blue = 99, Size = 25 }));
            stage.Sixtieths(31);
            Vector4 color = stage.Only.Color;
            Assert.That(color.X, Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(color.Y, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(color.Z, Is.EqualTo(0.99f).Within(0.001f));
            Assert.That(color.W, Is.EqualTo(0.4f).Within(0.005f));
            AssertSquare(Vector3.UnitX, Vector3.UnitZ, 2.5f);
        }

        [Test]
        public void ItsColorCanGoOverToTheSecond()
        {
            stage.Spray(One(CHANGES_COLOR, new SprayDigits
            {
                Red = 90, Green = 0, Blue = 50, Second = "109050", Loss = 1,
            }));

            // Nothing for 0.255 seconds, then a hundredth of what is left in each sixtieth, and so on.
            stage.Sixtieths(15);
            Assert.That(stage.Only.Color.X, Is.EqualTo(0.9f).Within(0.012f));
            stage.Sixtieths(46);
            double left = Math.Pow(0.99, 15) * Math.Pow(0.98, 15) * Math.Pow(0.97, 15);
            Assert.That(stage.Only.Color.X, Is.EqualTo(0.1 + 0.8 * left).Within(0.03));
            Assert.That(stage.Only.Color.Y, Is.EqualTo(0.9 - 0.9 * left).Within(0.03));
            Assert.That(stage.Only.Color.Z, Is.EqualTo(0.5f).Within(0.001f));
            stage.Sixtieths(300);
            Assert.That(stage.Only.Color.X, Is.EqualTo(0.1f).Within(0.01f));
        }

        [Test]
        public void OneBitKeepsItOpaqueToItsEnd()
        {
            stage.Spray(One(IS_OPAQUE, new SprayDigits { Speed = 40 }));
            stage.Sixtieths(59);
            Assert.That(stage.Only.Color.W, Is.EqualTo(1f));
            Assert.That(ParticleStage.MiddleOf(stage.Only).Z, Is.GreaterThan(50f));
            stage.Sixtieths(4);
            Assert.That(ParticleStage.MiddleOf(stage.Only).Z, Is.LessThan(1f), "that is the next one");
        }

        // Its alpha is 0.5 after half a second, and 0.1 after 0.9 seconds.
        [TestCase(0u, 30, 6f)]
        [TestCase(GROWS_AS_IT_FADES, 30, 12f)]
        [TestCase(GROWS_AS_IT_FADES, 54, 40f)]
        [TestCase(SHRINKS, 30, 3f)]
        [TestCase(SHRINKS, 54, 0.6f)]
        [TestCase(SHRINKS, 59, 0.12f)]
        [TestCase(GROWS, 30, 20f)]
        [TestCase(GROWS, 54, 36f)]
        [TestCase(GROWS_AS_IT_FADES | SHRINKS, 30, 12f)]
        public void ItsSizeCanChange(uint bits, int sixtieths, float expected)
        {
            stage.Spray(One(bits, new SprayDigits { Alpha = 99, Loss = 99, Size = 60, Growth = 40 }));
            stage.Sixtieths(sixtieths + 1);
            Assert.That(ParticleStage.SizeOf(stage.Seen[0]), Is.EqualTo(expected).Within(expected * 0.03f));
        }

        [Test]
        public void ItIsNeverTooLarge()
        {
            stage.Spray(One(GROWS_AS_IT_FADES, new SprayDigits { Alpha = 99, Loss = 99, Size = 990 }));
            stage.Sixtieths(50);
            Assert.That(ParticleStage.SizeOf(stage.Seen[0]), Is.EqualTo(250f).Within(0.01f));
        }

        [Test]
        public void ItsPictureCanBeTurnedByQuarters()
        {
            string[] all =
            {
                MIRRORED, "0 1, 1 1, 1 0, 0 0", "1 1, 1 0, 0 0, 0 1", "1 0, 0 0, 0 1, 1 1",
            };
            stage.Spray(new SprayDigits { Number = 10, Pause = 0, Loss = 1, Bits = QUARTERS });
            stage.Sixtieths(40);
            string[] seen = stage.Seen.Select(patch => ParticleStage.PartsOf(patch)).ToArray();
            Assert.That(seen.Length, Is.EqualTo(400));
            foreach (string one in all)
            {
                Assert.That(seen.Count(parts => parts == one), Is.EqualTo(100).Within(35), one);
            }

            stage.Particles.EndSpray(stage.Level.Entities[1]);
            stage.Sixtieths(10);
            Assert.That(stage.Seen.Select(patch => ParticleStage.PartsOf(patch)), Is.EquivalentTo(seen), "they keep it");
            Assert.That(ParticleStage.SizeOf(stage.Seen[0]), Is.EqualTo(1f).Within(0.01f));
            ParticleStage.AssertNear(ParticleStage.UpOf(stage.Seen[0]), Vector3.UnitZ);
        }

        [TestCase(59, 30, 90f)]
        [TestCase(41, 30, -90f)]
        [TestCase(50, 30, 0f)]
        public void ItCanRollWithTheClock(int roll, int sixtieths, float expected)
        {
            // By the spray's time: both that are seen are turned alike.
            stage.Spray(new SprayDigits { Pause = 200, Loss = 1, Bits = ROLLS, Roll = roll });
            stage.Sixtieths(sixtieths);
            Assert.That(stage.Seen.Count, Is.EqualTo(2));
            foreach (Patch patch in stage.Seen)
            {
                Vector3 up = ParticleStage.UpOf(patch);
                float degrees = MathF.Atan2(-up.Y, up.Z) * 180f / MathF.PI;
                Assert.That(degrees, Is.EqualTo(expected).Within(4f));
                Assert.That(ParticleStage.PartsOf(patch), Is.EqualTo(MIRRORED));
            }
        }

        [Test]
        public void ItCanLieFlat()
        {
            stage.Spray(One(FLAT, new SprayDigits { Size = 30 }));
            stage.Sixtieths(5);
            AssertSquare(-Vector3.UnitY, -Vector3.UnitX, 3f);
        }

        [Test]
        public void ItCanBeAStripAlongItsWay()
        {
            stage.Spray(One(STRIP, new SprayDigits { Speed = 40, Growth = 19, Size = 30 }));
            stage.Sixtieths(31);
            Patch patch = stage.Only;

            // It goes up; the eye looks along X, so that its left is Y.
            ParticleStage.AssertNear(patch.First.Place, new Vector3(0f, 0f, 15f), 0.05f);
            ParticleStage.AssertNear(patch.Second.Place, new Vector3(0f, 0f, 35f), 0.05f);
            ParticleStage.AssertNear(patch.Third.Place, new Vector3(0f, 3f, 35f), 0.05f);
            ParticleStage.AssertNear(patch.Fourth.Place, new Vector3(0f, 3f, 15f), 0.05f);
            Assert.That(ParticleStage.PartsOf(patch), Is.EqualTo("0 0, 1 0, 1 1, 0 1"));
        }

        [Test]
        public void TheWidthOfAStripGoesAcrossTheLineToTheEye()
        {
            Entity entity = stage.Add("prop_pipe", new Vector3(0f, 1000f, 0f));
            stage.Particles.Spray(entity, "valve", One(STRIP, new SprayDigits { Speed = 40, Size = 30 }).ToString());
            stage.Sixtieths(2);

            // The eye looks along X, and sees it halfway to the left.
            Vector3 across = Vector3.Normalize(stage.Only.Fourth.Place - stage.Only.First.Place);
            ParticleStage.AssertNear(across, Vector3.Normalize(new Vector3(-1f, 1f, 0f)));
        }

        [TestCase(STRIP, 6f)]
        [TestCase(STRIP | GROWS_AS_IT_FADES, 12f)]
        [TestCase(STRIP | SHRINKS, 3f)]
        [TestCase(STRIP | GROWS, 20f)]
        public void TheWidthOfAStripChangesAsASizeDoes(uint bits, float expected)
        {
            stage.Spray(One(bits, new SprayDigits { Alpha = 99, Loss = 99, Speed = 40, Size = 60, Growth = 40 }));
            stage.Sixtieths(31);
            Assert.That(
                Vector3.Distance(stage.Only.First.Place, stage.Only.Fourth.Place),
                Is.EqualTo(expected).Within(expected * 0.03f));
        }

        [Test]
        public void ItCanRollAndBeTurnedByQuarters()
        {
            stage.Spray(new SprayDigits { Number = 10, Pause = 0, Loss = 1, Bits = QUARTERS | ROLLS, Roll = 59 });
            stage.Sixtieths(30);
            foreach (Patch patch in stage.Seen)
            {
                ParticleStage.AssertNear(ParticleStage.UpOf(patch), -Vector3.UnitY, 0.08f);
            }

            Assert.That(stage.Seen.Select(patch => ParticleStage.PartsOf(patch)).Distinct().Count(), Is.EqualTo(4));
        }

        [TestCase(QUARTERS | FLAT)]
        [TestCase(ROLLS | STRIP)]
        public void TheFirstShapeCounts(uint bits)
        {
            stage.Spray(One(bits, new SprayDigits { Speed = 40, Size = 30 }));
            stage.Sixtieths(31);
            ParticleStage.AssertNear(ParticleStage.UpOf(stage.Only), Vector3.UnitZ);
            Assert.That(ParticleStage.SizeOf(stage.Only), Is.EqualTo(3f).Within(0.01f));
        }

        [Test]
        public void SpraysThatAreAlikeHaveTheSamePaint()
        {
            stage.Spray(new SprayDigits());
            stage.Spray(new SprayDigits { Size = 20 });
            stage.Sixtieths(20);
            var paints = new HashSet<PatchPaint>(stage.Seen.Select(patch => patch.Paint));
            stage.Sixtieths(20);
            paints.UnionWith(stage.Seen.Select(patch => patch.Paint));
            Assert.That(paints.Count, Is.EqualTo(1));
        }

        // A spray that lets one out, and no more until that one has gone.
        private static SprayDigits One(uint bits, SprayDigits digits = null)
        {
            digits ??= new SprayDigits();
            digits.Bits = bits;
            digits.Most = 1;
            digits.Pause = 0;
            return digits;
        }

        private void AssertSquare(Vector3 right, Vector3 up, float size)
        {
            Patch patch = stage.Only;
            ParticleStage.AssertNear(patch.First.Place, (up - right) * size);
            ParticleStage.AssertNear(patch.Second.Place, (up + right) * size);
            ParticleStage.AssertNear(patch.Third.Place, (right - up) * size);
            ParticleStage.AssertNear(patch.Fourth.Place, (-right - up) * size);
        }
    }
}
