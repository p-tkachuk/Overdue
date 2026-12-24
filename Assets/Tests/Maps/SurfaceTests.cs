using System.Linq;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>How faces look: what hides what is behind it, how bright, and what moves.</summary>
    public sealed class SurfaceTests
    {
        private const uint WATER = 0x8;
        private const uint THIRD = 0x10;
        private const uint TWO_THIRDS = 0x20;
        private const uint STILL = 0x40000;
        private const uint DRIFTS = 0x200000;
        private const uint HALF = 0x10000000;
        private const uint QUARTER_LESS = 0x20000000;

        [TestCase(0u, Cover.Solid, 1f, 1f, true)]
        [TestCase(THIRD, Cover.SeeThrough, 0.5f, 0.33f, false)]
        [TestCase(TWO_THIRDS, Cover.SeeThrough, 0.5f, 0.66f, false)]
        [TestCase(THIRD | TWO_THIRDS, Cover.SeeThrough, 0.5f, 0.33f, false)]
        [TestCase(WATER, Cover.Solid, 0.5f, 1f, false)]
        [TestCase(WATER | THIRD, Cover.SeeThrough, 0.5f, 0.33f, false)]
        [TestCase(WATER | TWO_THIRDS, Cover.SeeThrough, 0.5f, 0.66f, false)]
        [TestCase(DRIFTS, Cover.Solid, 1f, 1f, true)]
        public void APictureWithoutAlphaGoesByTheFlags(
            uint flags, Cover cover, float brightness, float opacity, bool isLit) =>
            AssertLook(new MadeUpLevel().ReadFace("plain", flags), cover, brightness, opacity, isLit);

        [TestCase(0u, 1f, 1f, true)]
        [TestCase(THIRD, 1f, 1f, true)]
        [TestCase(TWO_THIRDS, 1f, 1f, true)]
        [TestCase(WATER, 0.5f, 0.33f, false)]
        [TestCase(WATER | TWO_THIRDS, 0.5f, 0.33f, false)]
        public void APictureWithAlphaIsSeenThrough(uint flags, float brightness, float opacity, bool isLit)
        {
            var level = new MadeUpLevel();
            level.Pictures.Add("textures/glass", true, 200);

            AssertLook(level.ReadFace("glass", flags), Cover.SeeThrough, brightness, opacity, isLit);
        }

        [TestCase(0u)]
        [TestCase(THIRD)]
        [TestCase(TWO_THIRDS)]
        public void APictureOfTheListIsCutOutWhateverItsFlags(uint flags)
        {
            var level = new MadeUpLevel();
            level.Pictures.Add("textures/yard/grate", true, 200);
            level.Files.All["textures/textureinfo.dat"] = Bytes("#wood\r\nyard/plank\r\n#alphatest yard/leaf\tYARD\\Grate\n");

            AssertLook(level.ReadFace("yard/grate", flags), Cover.CutOut, 1f, 1f, true);
        }

        [Test]
        public void OnlyOneSectionOfTheListCutsOut()
        {
            var level = new MadeUpLevel();
            level.Files.All["textures/textureinfo.dat"] =
                Bytes("plain-a #alphatest plain-b #wood plain-c #alphatest plain-d #unheard-of plain-e");

            Cover[] covers = new[] { "plain-a", "plain-b", "plain-c", "plain-d", "plain-e" }
                .Select(name => level.ReadFace(name).Surface.Cover).ToArray();

            Assert.That(covers.Take(4), Is.EqualTo(new[] { Cover.Solid, Cover.CutOut, Cover.Solid, Cover.CutOut }));
        }

        [Test]
        public void APictureThatIsMissingLooksLikeOneWithoutAlpha()
        {
            Face face = new MadeUpLevel().ReadFace("gone\\Away");

            AssertLook(face, Cover.Solid, 1f, 1f, true);
            Assert.That(face.Surface.Pictures, Is.EqualTo(new[] { "textures/gone/Away" }));
        }

        [TestCase(0u, Cover.Solid, 1f)]
        [TestCase(THIRD, Cover.SeeThrough, 1f)]
        [TestCase(TWO_THIRDS, Cover.SeeThrough, 1f)]
        [TestCase(WATER, Cover.Solid, 0.5f)]
        [TestCase(WATER | THIRD, Cover.SeeThrough, 1f)]
        public void InAMapWithoutLightWhatIsSeenThroughIsAsItsPicture(uint flags, Cover cover, float brightness) =>
            AssertLook(new MadeUpLevel().ReadFace("plain", flags, isLit: false), cover, brightness, 1f, false);

        [TestCase(0u, 0f)]
        [TestCase(DRIFTS, 1f)]
        [TestCase(DRIFTS | THIRD, 1f)]
        [TestCase(DRIFTS | HALF | QUARTER_LESS, 1f)]
        [TestCase(WATER, 0f)]
        [TestCase(WATER | DRIFTS, 0.5f)]
        [TestCase(WATER | DRIFTS | HALF, 0.25f)]
        [TestCase(WATER | DRIFTS | STILL, 0.5f)]
        public void APictureDrifts(uint flags, float drift) =>
            Assert.That(new MadeUpLevel().ReadFace("plain", flags).Surface.Drift, Is.EqualTo(drift).Within(1e-6f));

        [TestCase(WATER, 1f)]
        [TestCase(WATER | HALF, 0.5f)]
        [TestCase(WATER | QUARTER_LESS, 0.75f)]
        [TestCase(WATER | HALF | QUARTER_LESS, 0.25f)]
        [TestCase(WATER | STILL, 0f)]
        [TestCase(WATER | STILL | HALF, 0f)]
        public void WaterHasWaves(uint flags, float wave)
        {
            Surface surface = new MadeUpLevel().ReadFace("plain", flags).Surface;

            Assert.That(surface.IsWater, Is.True);
            Assert.That(surface.Wave, Is.EqualTo(wave).Within(1e-6f));
            Assert.That(surface.IsWaveShaded, Is.EqualTo(wave > 0));
        }

        [TestCase(0u)]
        [TestCase(HALF)]
        [TestCase(STILL)]
        public void WhatIsNoWaterHasNoWaves(uint flags)
        {
            Surface surface = new MadeUpLevel().ReadFace("plain", flags).Surface;

            Assert.That(surface.IsWater, Is.False);
            Assert.That(surface.Wave, Is.Zero);
            Assert.That(surface.IsWaveShaded, Is.False);
        }

        [TestCase(WATER, true)]
        [TestCase(WATER | THIRD, false)]
        public void WithoutLightWavesShadeOnlySolidWater(uint flags, bool isShaded)
        {
            Surface surface = new MadeUpLevel().ReadFace("plain", flags, isLit: false).Surface;

            Assert.That(surface.Wave, Is.EqualTo(1f));
            Assert.That(surface.IsWaveShaded, Is.EqualTo(isShaded));
        }

        [Test]
        public void SkyOnABodyIsAPictureInFullLight()
        {
            var map = new MadeUpMap { Light = new byte[75] };
            map.AddFace(map.AddFinish("plain", 0x4), MadeUpMap.Floor(0, 0, 64, 64), new byte[] { 0 }, 0, body: 1);

            AssertLook(new MadeUpLevel().Read(map).Faces.Single(), Cover.Solid, 1f, 1f, false);
        }

        [Test]
        public void FacesThatLookTheSameShareTheirSurface()
        {
            var made = new MadeUpMap();
            int one = made.AddFinish("plain");
            int moved = made.AddFinish("plain", across: new System.Numerics.Vector4(1, 0, 0, 24));
            int other = made.AddFinish("plain", THIRD);
            made.AddFace(one, MadeUpMap.Floor(0, 0, 64, 64));
            made.AddFace(moved, MadeUpMap.Floor(64, 0, 128, 64));
            made.AddFace(other, MadeUpMap.Floor(128, 0, 192, 64));
            made.AddFace(one, MadeUpMap.Floor(0, 0, 64, 64, 8), body: 1);
            Surface[] surfaces = new MadeUpLevel().Read(made).Faces.Select(face => face.Surface).ToArray();

            Assert.That(surfaces[1], Is.SameAs(surfaces[0]));
            Assert.That(surfaces[3], Is.SameAs(surfaces[0]));
            Assert.That(surfaces[2], Is.Not.SameAs(surfaces[0]));
        }

        // ---- Pictures that take turns

        [Test]
        public void TheWorldShowsAllPicturesInTurnFromItsOwnOn()
        {
            Face[] faces = ReadTurns("func_wall");

            AssertTurns(faces[0], 2, "+0plain", "+1plain", "+2plain");
            AssertTurns(faces[1], 2, "+1plain", "+2plain", "+0plain");
            AssertTurns(faces[2], 0, "+0plain");
        }

        [Test]
        public void AButtonShowsTwoPicturesInTurnAndOtherBodiesOne()
        {
            AssertTurns(ReadTurns("func_button")[3], 2, "+1plain", "+2plain");
            AssertTurns(ReadTurns("func_wall")[3], 0, "+1plain");
        }

        [Test]
        public void TurnsThatDoNotComeBackToTheFirstEndWhereOneComesAgain()
        {
            var made = new MadeUpMap();
            made.AddFinish("plain-start", next: 1);
            made.AddFinish("plain-b", next: 2);
            made.AddFinish("plain-c", next: 1);
            made.AddFinish("plain-end", next: 1);
            made.AddFace(0, MadeUpMap.Floor(0, 0, 64, 64));

            AssertTurns(new MadeUpLevel().Read(made).Faces.Single(), 2, "plain-start", "plain-b", "plain-c");
        }

        // Three pictures that lead round: a face that starts with the first, one that starts with the second, one that
        // is seen through, and one of a body.
        private static Face[] ReadTurns(string bodyClass)
        {
            var made = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }{ \"model\" \"*1\" \"classname\" \"" + bodyClass + "\" }",
            };
            // Next is a number above 0, so another finish has the first place.
            made.AddFinish("plain");
            made.AddFinish("+0plain", next: 2);
            made.AddFinish("+1plain", next: 3);
            made.AddFinish("+2plain", next: 1);
            made.AddFinish("+0plain", TWO_THIRDS, next: 2);
            made.AddFace(1, MadeUpMap.Floor(0, 0, 64, 64));
            made.AddFace(2, MadeUpMap.Floor(64, 0, 128, 64));
            made.AddFace(4, MadeUpMap.Floor(128, 0, 192, 64));
            made.AddFace(2, MadeUpMap.Floor(0, 0, 64, 64, 8), body: 1);
            return new MadeUpLevel().Read(made).Faces.ToArray();
        }

        private static void AssertTurns(Face face, float perSecond, params string[] names)
        {
            Assert.That(face.Surface.Pictures, Is.EqualTo(names.Select(name => "textures/" + name)));
            Assert.That(face.Surface.PicturesPerSecond, Is.EqualTo(perSecond));
        }

        private static void AssertLook(Face face, Cover cover, float brightness, float opacity, bool isLit)
        {
            Assert.That(face.Surface.Cover, Is.EqualTo(cover));
            Assert.That(face.Surface.Brightness, Is.EqualTo(brightness));
            Assert.That(face.Surface.Opacity, Is.EqualTo(opacity).Within(1e-6f));
            Assert.That(face.LightWidth > 0, Is.EqualTo(isLit));
        }

        private static byte[] Bytes(string text) => System.Text.Encoding.ASCII.GetBytes(text);
    }
}
