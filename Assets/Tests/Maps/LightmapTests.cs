using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>The lightmaps of faces, and how lamps and glows change them.</summary>
    public sealed class LightmapTests
    {
        // ---- Size and place

        [TestCase(0, 64, 5)]
        [TestCase(8, 40, 4)]
        [TestCase(0, 65, 6)]
        [TestCase(-24, 8, 4)]
        [TestCase(100, 110, 2)]
        public void ALightmapHasASampleForEvery16Pixels(float left, float right, int columns)
        {
            Face face = ReadLit(MadeUpMap.Floor(left, 0, right, 32), new Vector4(1, 0, 0, 0));

            Assert.That(face.LightWidth, Is.EqualTo(columns));
            Assert.That(face.LightHeight, Is.EqualTo(3));
        }

        [Test]
        public void APlaceIsRoundedOnceBeforeItIsDivided()
        {
            // In whole double precision, and with a rounding after each step, it is 8 samples wide.
            var outline = new[]
            {
                new Vector3(624, -184, 0), new Vector3(624, -88, 0), new Vector3(720, -120, 0),
                new Vector3(688, -184, 0),
            };

            Assert.That(ReadLit(outline, new Vector4(0.6f, 0.6f, 0, -24)).LightWidth, Is.EqualTo(7));
        }

        [Test]
        public void ACornersPlaceOnTheLightmapIsInSamples()
        {
            Face face = ReadLit(MadeUpMap.Floor(8, 0, 40, 32), new Vector4(1, 0, 0, 0));

            Assert.That(face.Corners.First(corner => corner.Place.X == 8 && corner.Place.Y == 32).OnLight,
                Is.EqualTo(new Vector2(1, 0.5f)));
            Assert.That(face.Corners.First(corner => corner.Place.X == 40 && corner.Place.Y == 0).OnLight,
                Is.EqualTo(new Vector2(3, 2.5f)));
        }

        [TestCase(-1, 1, false)]
        [TestCase(0, 0, false)]
        [TestCase(0, 1, true)]
        [TestCase(1, 1, false)]
        [TestCase(0, 2, false)]
        public void AFaceWithoutAllItsSamplesHasNoLightmap(int offset, int lamps, bool isLit)
        {
            var map = new MadeUpMap { Light = new byte[75] };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 64, 64), new byte[lamps], offset);
            Face face = new MadeUpLevel().Read(map).Faces.Single();

            Assert.That((face.LightWidth, face.LightHeight), Is.EqualTo(isLit ? (5, 5) : (0, 0)));
        }

        // ---- Lamps

        [Test]
        public void ALightmapIsThatOfItsLampTheTopRowFirst()
        {
            byte[] light = Enumerable.Range(0, 12).Select(value => (byte)(value * 20)).ToArray();

            Assert.That(Paint(light, new byte[] { 0 }, new Lights()), Is.EqualTo(light));
        }

        [Test]
        public void TheLightmapsOfSeveralLampsAreAdded()
        {
            byte[] light = Repeat(10, 20, 30).Concat(Repeat(1, 2, 3)).Concat(Repeat(100, 0, 0)).ToArray();

            Assert.That(Paint(light, new byte[] { 0, 0, 40 }, new Lights()), Is.EqualTo(Repeat(111, 22, 33)));
        }

        [Test]
        public void WhatIsTooBrightKeepsItsHue()
        {
            byte[] light = Repeat(200, 100, 50).Concat(Repeat(200, 100, 50)).ToArray();

            AssertNear(Paint(light, new byte[] { 0, 0 }, new Lights()), Repeat(255, 127, 64));
        }

        [TestCase(0, 120)]
        [TestCase(1, 0)]
        [TestCase(2, 60)]
        [TestCase(3, 120)]
        [TestCase(601, 0)]
        public void ALampFlickersByTheLettersOfItsText(long step, int expected) =>
            // Its text is "mag".
            AssertNear(Paint(Repeat(120, 120, 120), new byte[] { 1 }, new Lights { Step = step }),
                Repeat((byte)expected, (byte)expected, (byte)expected));

        [TestCase((byte)2)]
        [TestCase((byte)9)]
        public void NoLampCountsMoreThanOnceOnAFace(byte lamp) =>
            // The text of 2 is "z"; 9 has none.
            Assert.That(Paint(Repeat(100, 0, 0), new[] { lamp }, new Lights()), Is.EqualTo(Repeat(100, 0, 0)));

        [Test]
        public void ALampThatIsSwitchedIsOnOrOut()
        {
            byte[] light = Repeat(100, 0, 0).Concat(Repeat(0, 50, 0)).ToArray();
            var lights = new Lights();
            lights.Out.Add(33);

            Assert.That(Paint(light, new byte[] { 33, 34 }, lights), Is.EqualTo(Repeat(0, 50, 0)));
            lights.Out.Remove(33);
            Assert.That(Paint(light, new byte[] { 33, 34 }, lights), Is.EqualTo(Repeat(100, 50, 0)));
        }

        // ---- What has changed

        [Test]
        public void AtFirstAllFacesWithALightmapAreGivenAndThenThoseThatHaveChanged()
        {
            // One is steady, one flickers, one can be switched, and one has no lightmap.
            IMap map = ReadRow(new byte[] { 0 }, new byte[] { 1 }, new byte[] { 0, 40 }, new byte[0]);
            ILightmaps light = map.Light();
            var lights = new Lights();

            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(Numbers(light.Update(lights)), Is.Empty);
            lights.Step = 1;
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 1 }));
            lights.Step = 4;
            Assert.That(Numbers(light.Update(lights)), Is.Empty, "the same letter three steps later");
            lights.Out.Add(40);
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 2 }));
            lights.Out.Remove(40);
            lights.Step = 3;
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void ALampThatOnlyGetsBrighterThanOnceIsNoChange()
        {
            // The text of 3 is "zy": both letters are above "m".
            ILightmaps light = ReadRow(new byte[] { 3 }).Light();
            light.Update(new Lights());

            Assert.That(light.Update(new Lights { Step = 1 }), Is.Empty);
        }

        [Test]
        public void TwoWhoDrawAMapDoNotDisturbEachOther()
        {
            IMap map = ReadRow(new byte[] { 0 });
            map.Light().Update(new Lights());

            Assert.That(map.Light().Update(new Lights()).Count, Is.EqualTo(1));
        }

        [Test]
        public void AFaceIsPaintedAsItWasAtTheLastUpdate()
        {
            var map = new MadeUpMap { Light = Repeat(120, 0, 0) };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 16, 16), new byte[] { 1 }, 0);
            IMap read = new MadeUpLevel().Read(map);
            ILightmaps light = read.Light();
            var lights = new Lights();
            light.Update(lights);
            lights.Step = 1;

            var samples = new byte[12];
            light.Paint(read.Faces[0], samples);

            Assert.That(samples, Is.EqualTo(Repeat(120, 0, 0)));
        }

        // ---- Glows

        [TestCase(0f, 0, 0, 200)]
        [TestCase(50f, 0, 0, 150)]
        [TestCase(-50f, 0, 0, 150)]
        [TestCase(0f, 3, 0, 152)]
        [TestCase(0f, 8, 0, 72)]
        [TestCase(0f, 9, 0, 0)]
        [TestCase(140f, 0, 0, 0)]
        public void AGlowLightsTheSamplesNearIt(float height, int right, int down, int expected)
        {
            byte[] samples = PaintGlow(height);

            int at = (down * 17 + right) * 3;
            Assert.That(samples[at], Is.EqualTo(expected).Within(2));
            Assert.That(samples[at + 1], Is.Zero);
            Assert.That(samples[at + 2], Is.EqualTo(expected / 2).Within(2));
        }

        [TestCase(1, 1, 177)]
        [TestCase(3, 2, 142)]
        [TestCase(5, 5, 87)]
        public void AGlowIsAboutRound(int right, int down, int expected) =>
            Assert.That(PaintGlow(0f)[(down * 17 + right) * 3], Is.EqualTo(expected).Within(8));

        [Test]
        public void AGlowIsAddedToTheLampsBeforeTheHueIsKept()
        {
            var map = new MadeUpMap { Light = Repeat(255, 255, 255) };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 16, 16), new byte[] { 0 }, 0);
            IMap read = new MadeUpLevel().Read(map);
            var lights = new Lights();
            lights.Glows.Add(new Glow(new Vector3(0, 16, 0), 255, new Vector3(1, 0, 0)));
            ILightmaps light = read.Light();
            light.Update(lights);
            var samples = new byte[12];
            light.Paint(read.Faces[0], samples);

            AssertNear(samples.Take(3).ToArray(), new byte[] { 255, 127, 127 });
        }

        [Test]
        public void TheFacesThatAGlowReachesChangeAndOnceMoreWhenItIsGone()
        {
            IMap map = ReadRow(new byte[] { 0 }, new byte[] { 0 }, new byte[] { 0 });
            ILightmaps light = map.Light();
            var lights = new Lights();
            light.Update(lights);

            // Above the second of the three, which are 16 units wide and 400 apart.
            lights.Glows.Add(new Glow(new Vector3(408, 8, 10), 150, Vector3.One));
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 1 }));
            lights.Glows.Clear();
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 1 }));
            Assert.That(Numbers(light.Update(lights)), Is.Empty);
        }

        [Test]
        public void AGlowThatStaysAsItIsChangesNothing()
        {
            IMap map = ReadRow(new byte[] { 0 }, new byte[] { 1 });
            ILightmaps light = map.Light();
            var lights = new Lights();
            lights.Glows.Add(new Glow(new Vector3(8, 8, 10), 150, Vector3.One));
            light.Update(lights);

            Assert.That(Numbers(light.Update(lights)), Is.Empty);
            lights.Step = 1;
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 1 }), "only the lamp that flickers");
            lights.Glows[0] = new Glow(new Vector3(8, 8, 10), 140, Vector3.One);
            Assert.That(Numbers(light.Update(lights)), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AnUpdateWithoutChangesMakesNoGarbage()
        {
            IMap map = ReadRow(new byte[] { 0 }, new byte[] { 1 }, new byte[] { 40 });
            ILightmaps light = map.Light();
            var lights = new Lights();
            var samples = new byte[12];
            for (int warm = 0; warm < 100; warm++)
            {
                lights.Step++;
                light.Update(lights);
                light.Paint(map.Faces[1], samples);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 1000; frame++)
            {
                lights.Step = frame / 6;
                light.Update(lights);
                light.Paint(map.Faces[1], samples);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(20000));
        }

        // ---- Helpers

        // A dark lightmap of 17 by 17 samples, with a glow above the first one.
        private static byte[] PaintGlow(float height)
        {
            var map = new MadeUpMap { Light = new byte[17 * 17 * 3] };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 256, 256), new byte[] { 0 }, 0);
            IMap read = new MadeUpLevel().Read(map);
            var lights = new Lights();
            lights.Glows.Add(new Glow(new Vector3(0, 256, height), 200, new Vector3(1, 0, 0.5f)));
            ILightmaps light = read.Light();
            light.Update(lights);
            var samples = new byte[17 * 17 * 3];
            light.Paint(read.Faces[0], samples);
            return samples;
        }

        // Samples of 2 by 2, all the same.
        private static byte[] Repeat(byte red, byte green, byte blue) =>
            Enumerable.Range(0, 4).SelectMany(_ => new[] { red, green, blue }).ToArray();

        // The lightmap of 2 by 2 samples of a face of 16 by 16 units.
        private static byte[] Paint(byte[] light, byte[] lamps, Lights lights)
        {
            var map = new MadeUpMap { Light = light };
            map.AddFace(map.AddFinish("plain"), MadeUpMap.Floor(0, 0, 16, 16), lamps, 0);
            IMap read = new MadeUpLevel().Read(map);
            ILightmaps lightmaps = read.Light();
            lightmaps.Update(lights);
            var samples = new byte[12];
            lightmaps.Paint(read.Faces.Single(), samples);
            return samples;
        }

        // Faces of 2 by 2 samples in a row, 400 units apart, each with these lamps.
        private static IMap ReadRow(params byte[][] lamps)
        {
            var map = new MadeUpMap { Light = Enumerable.Repeat((byte)100, 48).ToArray() };
            int finish = map.AddFinish("plain");
            for (int number = 0; number < lamps.Length; number++)
            {
                map.AddFace(finish, MadeUpMap.Floor(number * 400, 0, number * 400 + 16, 16), lamps[number], 0);
            }

            return new MadeUpLevel().Read(map);
        }

        private static Face ReadLit(Vector3[] outline, Vector4 across)
        {
            var map = new MadeUpMap { Light = new byte[3 * 100] };
            map.AddFace(map.AddFinish("plain", across: across), outline, new byte[] { 0 }, 0);
            return new MadeUpLevel().Read(map).Faces.Single();
        }

        private static int[] Numbers(IEnumerable<Face> faces) =>
            faces.Select(face => face.Number).OrderBy(number => number).ToArray();

        private static void AssertNear(byte[] samples, byte[] expected)
        {
            for (int at = 0; at < expected.Length; at++)
            {
                Assert.That(samples[at], Is.EqualTo(expected[at]).Within(1), $"byte {at}");
            }
        }
    }
}
