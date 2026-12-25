using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Who sprays, when and how much. The frames are those of a screen with sixty in a second.</summary>
    public sealed class SprayTests
    {
        private ParticleStage stage;

        [SetUp]
        public void SetUp() => stage = new ParticleStage();

        [Test]
        public void ASpewSpraysFromItsPlaceAndOffsetByItself()
        {
            Entity entity = stage.Add(
                "Spew", Vector3.Zero, "message", new SprayDigits().ToString(), "offset", "1 2 30");
            entity.PutAt(new Vector3(100f, 0f, 0f), new Vector3(0f, 90f, 0f));
            stage.Sixtieths(2);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Only), new Vector3(101f, 2f, 30f));
        }

        [TestCase(0f, 0f, 1f, 0f, 0f)]
        [TestCase(0f, 90f, 0f, 1f, 0f)]
        [TestCase(-90f, 0f, 0f, 0f, 1f)]
        [TestCase(30f, 180f, -0.866f, 0f, -0.5f)]
        public void ASpewSpraysAlongItsAngles(float pitch, float yaw, float x, float y, float z)
        {
            Entity entity = stage.Add(
                "spew", Vector3.Zero, "message", new SprayDigits { Speed = 40, Pause = 999 }.ToString());
            entity.PutAt(Vector3.Zero, new Vector3(pitch, yaw, 0f));
            stage.Sixtieths(31);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Only), new Vector3(x, y, z) * 15f, 0.05f);
        }

        [Test]
        public void WeatherFallsFromTheTopOfItsBox()
        {
            Entity entity = stage.Add(
                "func_particle", new Vector3(500f, 0f, 0f), "message",
                new SprayDigits { Speed = 40, Pause = 0, Loss = 1 }.ToString());
            entity.Lowest = new Vector3(-100f, -50f, -200f);
            entity.Highest = new Vector3(100f, 50f, 300f);
            var starts = new List<Vector3>();
            stage.Sixtieths(80, () => starts.Add(stage.Seen
                .Select(patch => ParticleStage.MiddleOf(patch)).OrderByDescending(place => place.Z).First()));
            Assert.That(starts.Select(place => place.Z), Is.All.EqualTo(300f).Within(0.1f));
            Assert.That(starts.Min(place => place.X), Is.InRange(399f, 420f));
            Assert.That(starts.Max(place => place.X), Is.InRange(580f, 601f));
            Assert.That(starts.Min(place => place.Y), Is.InRange(-51f, -40f));
            Assert.That(starts.Max(place => place.Y), Is.InRange(40f, 51f));
            Assert.That(
                stage.Seen.Min(patch => ParticleStage.MiddleOf(patch).Z),
                Is.EqualTo(300f - 60f * (79f / 60f) * (79f / 60f)).Within(1f), "straight down");
        }

        [Test]
        public void WhatIsAskedForSpraysUpFromTheEntity()
        {
            Entity entity = stage.Add("prop_pipe", new Vector3(7f, 8f, 9f));
            entity.PutAt(entity.Place, new Vector3(0f, 90f, 0f));
            stage.Particles.Spray(entity, "valve", new SprayDigits { Speed = 40, Pause = 0, Most = 1 }.ToString());
            stage.Sixtieths(12);
            ParticleStage.AssertNear(
                ParticleStage.MiddleOf(stage.Only), new Vector3(7f, 8f, 9f + 60f * 11f * 11f / 3600f), 0.05f);
        }

        [TestCase("spew")]
        [TestCase("func_particle")]
        public void ARowThatIsTooShortIsNoSpray(string name)
        {
            string digits = new SprayDigits().ToString();
            stage.Add(name, Vector3.Zero, "message", digits.Substring(0, 40));
            stage.Add(name, Vector3.Zero);
            stage.Particles.Spray(stage.Add("prop_pipe", Vector3.Zero), "valve", "end");
            stage.Sixtieths(5);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(stage.Log, Is.Empty);
            stage.Add(name, Vector3.Zero, "message", digits.Substring(0, 41));
            stage.Sixtieths(5);
            Assert.That(stage.Seen, Is.Not.Empty);
        }

        [Test]
        public void OthersWithARowOfDigitsDoNotSpray()
        {
            stage.Add("prop_sign", Vector3.Zero, "message", new SprayDigits().ToString());
            stage.Sixtieths(5);
            Assert.That(stage.Seen, Is.Empty);
        }

        // In a second, each lasting longer than that. One that was asked for begins with its pause.
        [TestCase(0, 60, 60)]
        [TestCase(16, 60, 59)]
        [TestCase(17, 30, 29)]
        [TestCase(92, 10, 9)]
        [TestCase(100, 10, 9)]
        [TestCase(101, 9, 8)]
        [TestCase(250, 4, 3)]
        public void ThePauseIsCountedInSixtieths(int pause, int ofASpew, int ofOneAskedFor)
        {
            var digits = new SprayDigits { Pause = pause, Loss = 1 };
            stage.Add("spew", Vector3.Zero, "message", digits.ToString());
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(ofASpew));

            stage = new ParticleStage();
            stage.Spray(digits);
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(ofOneAskedFor));
        }

        [Test]
        public void WhatIsHeldBackIsTriedAgainAfterAWholePause()
        {
            // One lasts for 36 sixtieths, and every ten there is a try: at 10, and then only at 50.
            stage.Spray(new SprayDigits { Pause = 160, Alpha = 60, Loss = 99, Most = 1 });
            var seen = new List<int>();
            stage.Sixtieths(61, () => seen.Add(stage.Seen.Count));
            Assert.That(seen.Take(10), Is.All.Zero);
            Assert.That(seen.Skip(10).Take(35), Is.All.EqualTo(1));
            Assert.That(seen.Skip(48).Take(2), Is.All.Zero);
            Assert.That(seen.Skip(50), Is.All.EqualTo(1));
        }

        [TestCase(418, 6)] // 162.
        [TestCase(718, 4)] // 206.
        public void ALongPauseOfOneThatWasAskedForIsShorter(int pause, int expected)
        {
            stage.Spray(new SprayDigits { Pause = pause, Loss = 1 });
            stage.Sixtieths(61);
            Assert.That(stage.Seen.Count, Is.EqualTo(expected));
        }

        [Test]
        public void ALongPauseOfASpewIsAsItIsWritten()
        {
            stage.Add("spew", Vector3.Zero, "message", new SprayDigits { Pause = 418, Loss = 1 }.ToString());
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(3));
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 20f)]
        [TestCase(1f / 144f)]
        [TestCase(0.013f)]
        public void HowLongTheFramesAreDoesNotMatter(float frame)
        {
            stage.Add("spew", Vector3.Zero, "message", new SprayDigits { Pause = 40, Loss = 1 }.ToString());
            stage.Pass(1.99f, frame);
            Assert.That(stage.Seen.Count, Is.EqualTo(40).Within(1));
        }

        [Test]
        public void WhatIsAskedForStopsAtTheMostBatches()
        {
            // Each of a batch that ends makes room for a whole batch.
            stage.Spray(new SprayDigits { Pause = 0, Loss = 1, Number = 3, Most = 5 });
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(15));
        }

        [Test]
        public void WhatIsScatteredMakesNoRoomWhenItIsGone()
        {
            stage.Spray(new SprayDigits
            {
                Pause = 0, Alpha = 50, Loss = 99, Number = 2, Most = 4, Bits = 0x8000000,
            });
            stage.Sixtieths(20);
            Assert.That(stage.Seen.Count, Is.EqualTo(8));
            stage.Sixtieths(20);
            stage.Sixtieths(200, () => Assert.That(stage.Seen, Is.Empty));
        }

        [Test]
        public void WhatIsScatteredEndsAlsoWhenThePausesAreLongerThanTheLives()
        {
            stage.Spray(new SprayDigits
            {
                Pause = 200, Alpha = 50, Loss = 99, Number = 1, Most = 4, Bits = 0x8000000,
            });
            stage.Sixtieths(50);
            Assert.That(stage.Seen, Is.Not.Empty);
            stage.Sixtieths(50);
            stage.Sixtieths(100, () => Assert.That(stage.Seen, Is.Empty));
        }

        [Test]
        public void EachThatIsGoneMakesRoomForABatch()
        {
            stage.Spray(new SprayDigits { Pause = 0, Alpha = 50, Loss = 99, Number = 2, Most = 4 });
            stage.Sixtieths(30);
            Assert.That(stage.Seen.Count, Is.EqualTo(8));
            stage.Sixtieths(10);
            Assert.That(stage.Seen.Count, Is.EqualTo(16).Within(2), "twice as many after the first have gone");
        }

        [TestCase(1, 5, 4)]
        [TestCase(1, 2, 1)]
        [TestCase(1, 1, 0)]
        public void ASpewLetsOneLessOut(int number, int most, int expected)
        {
            stage.Add("spew", Vector3.Zero, "message", new SprayDigits
            {
                Pause = 0, Loss = 1, Number = number, Most = most,
            }.ToString());
            stage.Sixtieths(30);
            Assert.That(stage.Seen.Count, Is.EqualTo(expected));
        }

        [Test]
        public void OfABatchOfASpewOnlyTheLastIsHeldBack()
        {
            stage.Add("spew", Vector3.Zero, "message", new SprayDigits
            {
                Pause = 100, Loss = 1, Number = 4, Most = 3,
            }.ToString());
            stage.Sixtieths(59);
            Assert.That(stage.Seen.Count, Is.EqualTo(2 * 4 + 8 * 3));
        }

        [Test]
        public void WhoIsHiddenSpraysNothingButWhatFliesGoesOn()
        {
            Entity entity = stage.Add("spew", Vector3.Zero, "message", new SprayDigits { Pause = 100 }.ToString());
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(10));
            entity.Look.IsHidden = true;
            stage.Sixtieths(30);
            Assert.That(stage.Seen.Count, Is.EqualTo(5));
            stage.Sixtieths(40);
            Assert.That(stage.Seen, Is.Empty);
            entity.Look.IsHidden = false;
            stage.Sixtieths(30);
            Assert.That(stage.Seen.Count, Is.EqualTo(5));
        }

        [Test]
        public void OfOneWhoHasLeftWhatFliesGoesOn()
        {
            Entity entity = stage.Spray(new SprayDigits { Pause = 100 });
            stage.Sixtieths(60);
            stage.Level.Remove(entity);
            stage.Sixtieths(30);
            Assert.That(stage.Seen.Count, Is.EqualTo(5));
            stage.Sixtieths(40);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void ASprayIsEndedByItsName()
        {
            Entity entity = stage.Add("prop_pipe", Vector3.Zero);
            foreach ((string name, int size) in new[] { ("valve", 10), ("tap", 20), ("VALVE", 30), ("hose", 40) })
            {
                stage.Particles.Spray(entity, name, new SprayDigits { Pause = 0, Size = size }.ToString());
            }

            stage.Sixtieths(2);
            Assert.That(SizesNow(), Is.EqualTo("1 2 3 4"));
            stage.Particles.EndSpray(entity, "Valve");
            stage.Sixtieths(30);
            Assert.That(SizesNow(), Is.EqualTo("1 2 3 4"), "what flies goes on");
            stage.Sixtieths(40);
            Assert.That(SizesNow(), Is.EqualTo("2 3 4"), "only the first of that name");
            stage.Particles.EndSpray(entity, "pump");
            stage.Particles.EndSpray(entity);
            stage.Sixtieths(65);
            Assert.That(SizesNow(), Is.Empty);
        }

        [Test]
        public void ToEndAllDoesNotEndWhatTheMapHas()
        {
            Entity entity = stage.Add("spew", Vector3.Zero, "message", new SprayDigits().ToString());
            stage.Sixtieths(5);
            stage.Particles.EndSpray(entity);
            stage.Sixtieths(90);
            Assert.That(stage.Seen, Is.Not.Empty);
        }

        [Test]
        public void NoMoreThanFifteenAreOnOne()
        {
            Entity entity = stage.Add("prop_pipe", Vector3.Zero);
            Entity other = stage.Add("prop_pipe", Vector3.Zero);
            for (int index = 0; index < 16; index++)
            {
                stage.Particles.Spray(entity, "valve", new SprayDigits { Pause = 0, Most = 1 }.ToString());
            }

            Assert.That(stage.Log.Count, Is.EqualTo(1));
            stage.Particles.Spray(other, "valve", new SprayDigits { Pause = 0, Most = 1 }.ToString());
            stage.Sixtieths(5);
            Assert.That(stage.Seen.Count, Is.EqualTo(16));
            stage.Particles.EndSpray(entity, "valve");
            stage.Particles.Spray(entity, "valve", new SprayDigits { Pause = 0, Most = 1 }.ToString());
            Assert.That(stage.Log.Count, Is.EqualTo(1), "one has ended");
        }

        [Test]
        public void AllTogetherAreNoMoreThan1024()
        {
            stage.Add("spew", Vector3.Zero, "message", new SprayDigits { Pause = 0, Loss = 0, Number = 10 }.ToString());
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(600));
            stage.Spray(new SprayDigits { Pause = 0, Loss = 1, Number = 10 });
            stage.Sixtieths(60);
            Assert.That(stage.Seen.Count, Is.EqualTo(1024));
        }

        [Test]
        public void WhenSomeAreGoneThereIsRoomForOthers()
        {
            // Four that would have 300 each, as each lasts for half a second.
            for (int index = 0; index < 4; index++)
            {
                stage.Spray(new SprayDigits { Pause = 0, Alpha = 50, Loss = 99, Number = 10 });
            }

            stage.Sixtieths(300, () => Assert.That(stage.Seen.Count, Is.LessThanOrEqualTo(1024)));
            Assert.That(stage.Seen.Count, Is.GreaterThan(900));
        }

        private string SizesNow() => string.Join(" ", stage.Seen
            .Select(patch => (int)Math.Round(ParticleStage.SizeOf(patch))).Distinct().OrderBy(size => size));
    }
}
