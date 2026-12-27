using System;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What rests after it was harvested, read and written.</summary>
    internal sealed class RestInSaveTests : NewTestBase
    {
        private const int NEXT_DEED = 1696, NEXT_TIME = 1772, OF_NEST = 78, OF_FLOWER = 80;

        [TestCase("crate", OF_NEST, 62.5f, 625)]
        [TestCase("nest", OF_NEST, 62.5f, 625)]
        [TestCase("pickup", OF_FLOWER, 62.54f, 625)]
        [TestCase("pickup", OF_FLOWER, 3f, 30)]
        [TestCase("crate", OF_NEST, 0f, 0)]
        [TestCase("pickup", OF_FLOWER, 0f, 0)]
        [TestCase("crate", 77, 62.5f, 0)]
        [TestCase("crate", 79, 62.5f, 0)]
        [TestCase("pickup", 81, 62.5f, 0)]
        [TestCase("crate", 0, 62.5f, 0)]
        [TestCase("flyer", 23, 62.5f, 0)]
        public void ItRestsUntilTheSaveSays(string name, int deed, float seconds, long tick)
        {
            Entity one = OnlyMade(new WrittenEntity(2, name).Whole(NEXT_DEED, deed).Float(NEXT_TIME, seconds));

            Assert.That(one.RestsUntil, Is.EqualTo(tick));
        }

        [TestCase("crate", OF_NEST)]
        [TestCase("nest", OF_NEST)]
        [TestCase("pickup", OF_FLOWER)]
        public void OneThatWasHarvestedIsWritten(string name, int deed)
        {
            UnpackedSave.SavedNumbers one = Changed(new WrittenEntity(2, name), Harvest, "classname", name);
            Assert.That((one.Whole(NEXT_DEED), one.Float(NEXT_TIME)), Is.EqualTo((deed, 70f)));

            UnpackedSave.SavedNumbers made = Made(Harvest, "classname", name);
            Assert.That((made.Whole(NEXT_DEED), made.Float(NEXT_TIME)), Is.EqualTo((deed, 70f)), "in a new level");
        }

        [Test]
        public void OneThatRestsAgainRestsForLonger()
        {
            UnpackedSave.SavedNumbers one = Changed(Resting(), Harvest, "classname", "pickup");

            Assert.That((one.Whole(NEXT_DEED), one.Float(NEXT_TIME)), Is.EqualTo((OF_FLOWER, 70f)));
        }

        [Test]
        public void OneThatIsAwakeDoesNothingNext()
        {
            UnpackedSave.SavedNumbers one = Changed(Resting(), flower => flower.RestsUntil = 0, "classname", "pickup");

            Assert.That(one.Float(NEXT_TIME), Is.Zero);
        }

        [Test]
        public void OneThatGoesOnRestingStaysAsItWas()
        {
            Assert.That(Changed(Resting(), _ => { }, "classname", "pickup").Bytes, Is.EqualTo(Old));
        }

        [Test]
        public void WhatOthersDoNextIsLeftAlone()
        {
            WrittenEntity flyer = new WrittenEntity(2, "flyer").Whole(NEXT_DEED, 23).Float(NEXT_TIME, 50.1f);
            UnpackedSave.SavedNumbers one = Changed(flyer, some => some.Look.Alpha = 0.5f, "classname", "flyer");

            Assert.That((one.Whole(NEXT_DEED), one.Float(NEXT_TIME)), Is.EqualTo((23, 50.1f)));
        }

        // Until second 62.5, with a tick that no float has exactly.
        private static WrittenEntity Resting() =>
            new WrittenEntity(2, "pickup").Whole(NEXT_DEED, OF_FLOWER).Float(NEXT_TIME, 62.54f);

        private static void Harvest(Entity one)
        {
            one.RestsUntil = 700;
            one.Look.Blend = Blend.Adds;
            one.Look.Alpha = 0.33f;
        }
    }
}
