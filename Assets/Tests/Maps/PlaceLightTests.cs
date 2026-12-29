using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>The light on what stands somewhere.</summary>
    public sealed class PlaceLightTests
    {
        private const float DARKEST = 0.15f;

        [Test]
        public void ItIsTheSampleOfTheFloorBelow()
        {
            // 5 by 5 samples, each with a red of its own. Down on the picture is to -Y.
            var map = new MadeUpMap { Light = Samples(25, index => (byte)(50 + index * 8), 102, 204) };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 64, 64), new byte[] { 0 }, 0);
            IMap read = new MadeUpLevel().Read(map);

            AssertLight(read, new Vector3(3, 61, 40), new Vector3(50 / 255f, 0.4f, 0.8f));
            AssertLight(read, new Vector3(35, 61, 40), new Vector3(66 / 255f, 0.4f, 0.8f));
            // Nothing is blended: 47 is nearer to the third sample than to the second.
            AssertLight(read, new Vector3(47, 61, 1), new Vector3(66 / 255f, 0.4f, 0.8f));
            AssertLight(read, new Vector3(35, 20, 2000), new Vector3((50 + (2 * 5 + 2) * 8) / 255f, 0.4f, 0.8f));
        }

        [TestCase(-17.5f, 0)]
        [TestCase(-16.5f, 1)]
        [TestCase(-0.5f, 2)]
        [TestCase(15.5f, 2)]
        [TestCase(16f, 3)]
        public void APlaceGoesByAWholePixelTowardsThePicturesFirst(float x, int sample)
        {
            // 5 samples beside each other, the first one at -32.
            var map = new MadeUpMap { Light = Samples(10, index => (byte)(50 + index % 5 * 8), 102, 204) };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(-32, 0, 32, 16), new byte[] { 0 }, 0);

            AssertLight(
                new MadeUpLevel().Read(map), new Vector3(x, 8, 8), new Vector3((50 + sample * 8) / 255f, 0.4f, 0.8f));
        }

        [Test]
        public void EachColourIsLimitedByItself()
        {
            IMap map = ReadFloor(new byte[] { 0, 0 }, 10, 200, 100, 0, 200, 50);

            AssertLight(map, new Vector3(8, 8, 8), new Vector3(DARKEST, 1, 150 / 255f));
        }

        [TestCase(2047f, true)]
        [TestCase(2049f, false)]
        [TestCase(-1f, false)]
        public void ItReachesAFloorBelowIt(float height, bool isReached) => AssertLight(
            ReadFloor(new byte[] { 0 }, 102, 102, 102), new Vector3(8, 8, height), new Vector3(isReached ? 0.4f : DARKEST));

        [Test]
        public void WhereNothingIsBelowItIsDim() => AssertLight(
            ReadFloor(new byte[] { 0 }, 102, 102, 102), new Vector3(300, 8, 8), new Vector3(DARKEST));

        [Test]
        public void InAMapWithoutLightItIsFull()
        {
            var map = new MadeUpMap();
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 16, 16));

            AssertLight(new MadeUpLevel().Read(map), new Vector3(300, 8, 8), Vector3.One);
        }

        [Test]
        public void TheLightmapCountsAndNotTheOutline()
        {
            // A triangle, whose lightmap is a square and reaches 8 units beyond its corner at 24.
            var map = new MadeUpMap { Light = Samples(9, _ => 102, 102, 102) };
            map.AddFace(
                map.AddFinish("plain"), new[] { Vector3.Zero, new Vector3(0, 24, 0), new Vector3(24, 0, 0) },
                new byte[] { 0 }, 0);
            IMap read = new MadeUpLevel().Read(map);

            AssertLight(read, new Vector3(22, 22, 8), new Vector3(0.4f));
            AssertLight(read, new Vector3(30, 8, 8), new Vector3(0.4f));
            AssertLight(read, new Vector3(34, 8, 8), new Vector3(DARKEST));
        }

        [Test]
        public void TheFirstFaceBelowCounts()
        {
            IMap map = ReadTwo(0);

            AssertLight(map, new Vector3(8, 8, 90), new Vector3(0.4f));
            AssertLight(map, new Vector3(8, 8, 40), new Vector3(0.8f));
        }

        [TestCase(0x8u, 0.8f)]
        [TestCase(0x10u, 0.4f)]
        [TestCase(0x20u, 0.4f)]
        [TestCase(0x80u, 0.4f)]
        [TestCase(0x4u, 0.4f)]
        public void WaterIsPassedThroughAndNothingElse(uint flags, float expected) =>
            AssertLight(ReadTwo(flags), new Vector3(8, 8, 90), new Vector3(expected));

        [TestCase(0u)]
        [TestCase(0x20u)]
        public void AFaceWithoutSamplesEndsTheSearchToo(uint flags) =>
            AssertLight(ReadTwo(flags, hasLight: false), new Vector3(8, 8, 90), new Vector3(DARKEST));

        [Test]
        public void AFaceThatLooksAwayIsPassed()
        {
            var map = new MadeUpMap { Light = Samples(4, _ => 102, 102, 102).Concat(Samples(4, _ => 204, 204, 204)).ToArray() };
            int finish = map.AddFinish("plain");
            map.AddFace(finish, MadeUpMap.Ceiling(0, 0, 16, 16, 50), new byte[] { 0 }, 0);
            map.AddFace(finish, MadeUpMap.Floor(0, 0, 16, 16), new byte[] { 0 }, 12);

            AssertLight(new MadeUpLevel().Read(map), new Vector3(8, 8, 90), new Vector3(0.8f));
        }

        [Test]
        public void OtherBodiesDoNotCount()
        {
            var map = new MadeUpMap { Light = Samples(4, _ => 102, 102, 102).Concat(Samples(4, _ => 204, 204, 204)).ToArray() };
            int finish = map.AddFinish("plain");
            map.AddFace(finish, MadeUpMap.Floor(0, 0, 16, 16), new byte[] { 0 }, 0);
            map.AddFace(finish, MadeUpMap.Floor(0, 0, 16, 16, 50), new byte[] { 0 }, 12, body: 1);

            AssertLight(new MadeUpLevel().Read(map), new Vector3(8, 8, 90), new Vector3(0.4f));
        }

        [Test]
        public void OfFacesInOnePlaneTheOneThatCoversThePlaceCounts()
        {
            var map = new MadeUpMap { Light = Samples(4, _ => 102, 102, 102).Concat(Samples(4, _ => 204, 204, 204)).ToArray() };
            int finish = map.AddFinish("plain");
            map.AddFace(finish, MadeUpMap.Floor(0, 0, 16, 16), new byte[] { 0 }, 0);
            map.AddFace(finish, MadeUpMap.Floor(64, 0, 80, 16), new byte[] { 0 }, 12);

            AssertLight(new MadeUpLevel().Read(map), new Vector3(70, 8, 90), new Vector3(0.8f));
        }

        [Test]
        public void LampsFlickerAndAreSwitchedHereToo()
        {
            IMap map = ReadFloor(new byte[] { 1, 40 }, 102, 102, 102, 51, 51, 51);
            var lights = new Lights();
            AssertLight(map, new Vector3(8, 8, 8), new Vector3(0.6f), lights);
            // The text is "mag": half as bright.
            lights.Step = 2;
            AssertLight(map, new Vector3(8, 8, 8), new Vector3(0.4f), lights);
            lights.Out.Add(40);
            AssertLight(map, new Vector3(8, 8, 8), new Vector3(0.2f), lights);
        }

        [Test]
        public void ALampCanCountMoreThanOnce() =>
            // Its text is "z", which is 25 twelfths.
            AssertLight(ReadFloor(new byte[] { 2 }, 60, 60, 60), new Vector3(8, 8, 8), new Vector3(60 / 255f * 25 / 12));

        [Test]
        public void AGlowAddsToIt()
        {
            IMap map = ReadFloor(new byte[] { 0 }, 102, 0, 102);
            var lights = new Lights();
            lights.Glows.Add(new Glow(new Vector3(8, 8, 108), 164, new Vector3(1, 1, 0)));
            lights.Glows.Add(new Glow(new Vector3(8, 8, 500), 200, Vector3.One));

            // 100 units away with a reach of 164 is a quarter; the other one is too far away.
            AssertLight(map, new Vector3(8, 8, 8), new Vector3(0.65f, 0.25f, 0.4f), lights);
            AssertLight(map, new Vector3(300, 8, 8), new Vector3(DARKEST), lights);
        }

        [TestCase(0.25f, DARKEST)]
        [TestCase(0.75f, 0.3f)]
        public void WithoutAFloorAGlowShowsWhereItIsBrighterThanTheDarkest(float strength, float expected)
        {
            IMap map = ReadFloor(new byte[] { 0 }, 102, 102, 102);
            var lights = new Lights();
            // Of the reach of 256 units, 102.4 are left at the place.
            lights.Glows.Add(new Glow(new Vector3(300, 8, 161.6f), 256, new Vector3(strength)));

            AssertLight(map, new Vector3(300, 8, 8), new Vector3(expected), lights);
        }

        [Test]
        public void ItMakesNoGarbage()
        {
            IMap map = ReadTwo(0);
            var lights = new Lights();
            lights.Glows.Add(new Glow(new Vector3(8, 8, 108), 164, Vector3.One));
            map.LightAt(new Vector3(8, 8, 90), lights);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 10000; round++)
            {
                map.LightAt(new Vector3(8, 8, 90), lights);
            }

            // Walking through the glows may cost a little; ten thousand arrays may not.
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(500000));
        }

        // ---- Helpers

        // A floor of 16 by 16 units; each lamp has one colour for all samples.
        private static IMap ReadFloor(byte[] lamps, params byte[] colors)
        {
            var map = new MadeUpMap
            {
                Light = Enumerable.Range(0, lamps.Length)
                    .SelectMany(lamp => Samples(4, _ => colors[lamp * 3], colors[lamp * 3 + 1], colors[lamp * 3 + 2]))
                    .ToArray(),
            };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 16, 16), lamps, 0);
            return new MadeUpLevel().Read(map);
        }

        // A floor with these flags at a height of 50, and a brighter one below.
        private static IMap ReadTwo(uint flags, bool hasLight = true)
        {
            var map = new MadeUpMap { Light = Samples(4, _ => 102, 102, 102).Concat(Samples(4, _ => 204, 204, 204)).ToArray() };
            map.AddFace(
                map.AddFinish("plain", flags), MadeUpMap.Floor(0, 0, 16, 16, 50), new byte[] { 0 }, hasLight ? 0 : -1);
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 16, 16), new byte[] { 0 }, 12);
            return new MadeUpLevel().Read(map);
        }

        private static byte[] Samples(int count, Func<int, byte> red, byte green, byte blue) =>
            Enumerable.Range(0, count).SelectMany(index => new[] { red(index), green, blue }).ToArray();

        private static void AssertLight(IMap map, Vector3 place, Vector3 expected, Lights lights = null)
        {
            Vector3 light = map.LightAt(place, lights ?? new Lights());
            Assert.That(Vector3.Distance(light, expected), Is.LessThan(0.003f), $"{light}, expected {expected}");
        }
    }
}
