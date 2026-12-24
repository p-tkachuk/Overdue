using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>The sky and the fog of a level, and how lines of the console change them.</summary>
    public sealed class WeatherTests
    {
        private static readonly IWeathers WEATHERS = WeathersUnderTest.Create();

        // ---- Sky

        [Test]
        public void TheWorldNamesItsSky()
        {
            Sky sky = Of("\"sky\" \"late dusk\" \"skyrotate\" \"-2\" \"skyaxis\" \"0 1 1\"").Sky;

            Assert.That(sky.Pictures, Is.EqualTo(new[]
            {
                "graphics/sky/late duskrt", "graphics/sky/late duskbk", "graphics/sky/late dusklf",
                "graphics/sky/late duskft", "graphics/sky/late duskup", "graphics/sky/late duskdn",
            }));
            Assert.That(sky.DegreesPerSecond, Is.EqualTo(-2));
            Assert.That(sky.Axis, Is.EqualTo(new Vector3(0, 1, 1)));
        }

        [Test]
        public void ASkyWithoutANameIsBlackAndStill()
        {
            Sky sky = Of("").Sky;

            Assert.That(sky.Pictures, Is.Empty);
            Assert.That(sky.DegreesPerSecond, Is.Zero);
        }

        [Test]
        public void ASkyWithoutAnAxisDoesNotTurn() =>
            Assert.That(Of("\"sky\" \"dusk\" \"skyrotate\" \"5\"").Sky.DegreesPerSecond, Is.Zero);

        [TestCase("dawn", 0f)]
        [TestCase("dawn 5", 5f)]
        [TestCase("  dawn \t -1.5x ", -1.5f)]
        public void TheConsoleChangesTheSky(string words, float speed)
        {
            Weather weather = Of("\"sky\" \"dusk\"");
            WEATHERS.Advance(weather, 3);
            Assert.That(weather.SkySeconds, Is.EqualTo(3).Within(0.001));

            WEATHERS.ChangeSky(weather, words);

            Assert.That(weather.Sky.Pictures[0], Is.EqualTo("graphics/sky/dawnrt"));
            Assert.That(weather.Sky.DegreesPerSecond, Is.EqualTo(speed));
            Assert.That(weather.SkySeconds, Is.Zero);
            if (speed != 0)
            {
                Assert.That(weather.Sky.Axis, Is.EqualTo(Vector3.UnitZ));
            }
        }

        [Test]
        public void ALineWithoutANameLeavesTheSky()
        {
            Weather weather = Of("\"sky\" \"dusk\"");
            Sky before = weather.Sky;

            WEATHERS.ChangeSky(weather, " ");

            Assert.That(weather.Sky, Is.SameAs(before));
        }

        // ---- Fog

        [TestCase("", 0f, 1f, 1f, 1f)]
        [TestCase("0.002", 0.002f, 1f, 1f, 1f)]
        [TestCase("0.002 0.5 0 2", 0.002f, 0.5f, 0f, 2f)]
        [TestCase("0.002 0.5 0", 0.002f, 1f, 1f, 1f)]
        [TestCase("0.002 0.5 0 2 4000", 0.002f, 0.5f, 0f, 2f)]
        [TestCase(".5x junk 1 1", 0.5f, 0f, 1f, 1f)]
        public void AMapBeginsInItsFog(string words, float density, float red, float green, float blue) =>
            AssertFog(Of($"\"fog\" \"{words}\""), density, red, green, blue);

        [Test]
        public void ALineChangesTheFogAtOnce()
        {
            Weather weather = Of("\"fog\" \"0.001 1 0 0\"");

            WEATHERS.ChangeFog(weather, "0.002");
            AssertFog(weather, 0.002f, 1, 0, 0);
            WEATHERS.ChangeFog(weather, "0.003 0 0 1 0");
            AssertFog(weather, 0.003f, 0, 0, 1);
            WEATHERS.ChangeFog(weather, "");
            AssertFog(weather, 0.003f, 0, 0, 1);
        }

        [Test]
        public void ALineCanChangeTheFogSlowly()
        {
            Weather weather = Of("\"fog\" \"0.001 1 0 0\"");

            WEATHERS.ChangeFog(weather, "0.003 0 0 1 2000");
            AssertFog(weather, 0.001f, 1, 0, 0);
            WEATHERS.Advance(weather, 0.5f);
            AssertFog(weather, 0.0015f, 0.75f, 0, 0.25f);
            WEATHERS.Advance(weather, 1f);
            AssertFog(weather, 0.0025f, 0.25f, 0, 0.75f);
            WEATHERS.Advance(weather, 1f);
            AssertFog(weather, 0.003f, 0, 0, 1);
            WEATHERS.Advance(weather, 10f);
            AssertFog(weather, 0.003f, 0, 0, 1);
        }

        [Test]
        public void ANewChangeBeginsWhereTheLastOneIs()
        {
            Weather weather = Of("\"fog\" \"0 0 0 0\"");
            WEATHERS.ChangeFog(weather, "0.004 1 1 1 1000");
            WEATHERS.Advance(weather, 0.5f);

            WEATHERS.ChangeFog(weather, "0 0.5 0.5 0.5 1000");
            WEATHERS.Advance(weather, 0.5f);

            AssertFog(weather, 0.001f, 0.5f, 0.5f, 0.5f);
        }

        [Test]
        public void HowTheFogChangesIsInTheRecord()
        {
            Weather weather = Of("\"fog\" \"0.001 1 0 0\"");
            Assert.That(weather.FogAhead, Is.EqualTo(weather.Fog), "it does not change");

            WEATHERS.ChangeFog(weather, "0.003 0 0 1 2000");
            Assert.That(weather.FogAhead.Density, Is.EqualTo(0.003f));
            Assert.That(weather.FogAhead.Color, Is.EqualTo(Vector3.UnitZ));
            Assert.That(weather.FogSeconds, Is.EqualTo(2).Within(1e-4));
            WEATHERS.Advance(weather, 0.5f);
            Assert.That(weather.FogSeconds, Is.EqualTo(1.5).Within(1e-4));

            // Somebody else can go on with it, as after a save.
            var other = new Weather
            {
                Sky = weather.Sky, SkySeconds = weather.SkySeconds, Fog = weather.Fog, FogAhead = weather.FogAhead,
                FogSeconds = weather.FogSeconds,
            };
            IWeathers another = WeathersUnderTest.Create();
            another.Advance(other, 0.5f);
            AssertFog(other, 0.002f, 0.5f, 0, 0.5f);
            another.Advance(other, 1f);
            AssertFog(other, 0.003f, 0, 0, 1);
            Assert.That(other.FogSeconds, Is.Zero);
        }

        // ---- Bodies of fog

        [Test]
        public void ABodyOfFogHasItsColourAndFade()
        {
            FogBody fog = ReadFog("\"r\" \"1\" \"g\" \"0.5\" \"b\" \"0.25\" \"lighting\" \"75\"").Single();

            Assert.That(fog.Body, Is.EqualTo(1));
            Assert.That(fog.Color, Is.EqualTo(new Vector3(1, 0.5f, 0.25f)));
            Assert.That(fog.Fade, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(fog.Pulse, Is.Empty);
            Assert.That(fog.Corners.Count, Is.EqualTo(8));
            Assert.That(fog.Triangles.Count, Is.EqualTo(12));
        }

        // The body goes from 0 to 64 across, 0 to 32 along and 0 to 98 up. The ends lie 2 units below the lowest.
        [TestCase('0', 0f, 0f, 0f, 0.98f)]
        [TestCase('0', 0f, 0f, 98f, 0f)]
        [TestCase('1', 0f, 0f, 0f, 0.02f)]
        [TestCase('1', 0f, 0f, 98f, 1f)]
        [TestCase('2', 64f, 0f, 0f, 1f)]
        [TestCase('2', 0f, 0f, 0f, 2f / 66)]
        [TestCase('3', 64f, 0f, 0f, 0f)]
        [TestCase('4', 0f, 32f, 0f, 1f)]
        [TestCase('5', 0f, 0f, 0f, 32f / 34)]
        [TestCase('6', 0f, 0f, 0f, 1f)]
        [TestCase('9', 64f, 32f, 98f, 1f)]
        public void TheFirstDigitSaysWhereItIsStrongest(char digit, float x, float y, float z, float strength)
        {
            FogBody fog = ReadFog($"\"message\" \"{digit}00\"").Single();

            Assert.That(fog.Corners.First(corner => corner.Place == new Vector3(x, y, z)).Strength,
                Is.EqualTo(strength).Within(1e-4f));
        }

        [TestCase("0295", 17, 0.02f)]
        [TestCase("6530", 5, 0.05f)]
        [TestCase("61400", 79, 0.01f)]
        public void TheRestSaysHowItPulses(string message, int length, float step)
        {
            FogBody fog = ReadFog($"\"message\" \"{message}\"").Single();
            int half = length / 2;

            Assert.That(fog.Pulse.Count, Is.EqualTo(length));
            Assert.That(fog.Pulse[0], Is.Zero);
            Assert.That(fog.Pulse[1], Is.EqualTo(step).Within(1e-4f));
            Assert.That(fog.Pulse[half - 1], Is.EqualTo((half - 1) * step).Within(1e-4f));
            Assert.That(fog.Pulse[half], Is.EqualTo(half * step).Within(1e-4f));
            Assert.That(fog.Pulse[half + 1], Is.EqualTo((half - 1) * step).Within(1e-4f));
        }

        [TestCase("99")]
        [TestCase("090")]
        [TestCase("1905")]
        [TestCase("")]
        public void WithoutANumberItDoesNotPulse(string message) =>
            Assert.That(ReadFog($"\"message\" \"{message}\"").Single().Pulse, Is.Empty);

        [Test]
        public void OnlyFacesOfFogOnBodiesOfFogAreFog()
        {
            Assert.That(ReadFog("", className: "func_wall"), Is.Empty);
            Assert.That(ReadFog("", flags: 0x40000080), Is.Empty);
            Assert.That(ReadFog("", flags: 0), Is.Empty);
        }

        // ---- Helpers

        private static Weather Of(string words) => WEATHERS.Of(new MadeUpLevel().Read(
            new MadeUpMap { Things = "{ \"classname\" \"worldspawn\" " + words + " }" }));

        // A floor and a ceiling.
        private static FogBody[] ReadFog(string words, string className = "func_fog", uint flags = 0x40000000)
        {
            var made = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }{ \"model\" \"*1\" \"classname\" \"" + className + "\" " + words + " }",
            };
            int fog = made.AddFinish("plain", flags);
            made.AddFace(made.AddFinish("plain"), MadeUpMap.Floor(0, 0, 64, 64));
            made.AddFace(fog, MadeUpMap.Floor(0, 0, 64, 32), body: 1);
            made.AddFace(fog, MadeUpMap.Ceiling(0, 0, 64, 32, 98), body: 1);
            return new MadeUpLevel().Read(made).Fogs.ToArray();
        }

        private static void AssertFog(Weather weather, float density, float red, float green, float blue)
        {
            Assert.That(weather.Fog.Density, Is.EqualTo(density).Within(1e-5f));
            Assert.That(Vector3.Distance(weather.Fog.Color, new Vector3(red, green, blue)), Is.LessThan(0.002f),
                weather.Fog.Color.ToString());
        }
    }
}
