using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class LampAndHumTests
    {
        [Test]
        public void ALampCanBeOutAtFirst()
        {
            Level level = Enter(new WrittenMap()
                .With("classname", "light", "targetname", "stairs", "style", "33", "spawnflags", "1")
                .With("classname", "light", "targetname", "hall", "style", "34")
                .With("classname", "light", "targetname", "yard", "style", "35", "spawnflags", "0"));

            Assert.That(level.Lights.Out, Is.EquivalentTo(new[] { 33 }));
        }

        [Test]
        public void TheLastLightDecidesForAStyle()
        {
            Level level = Enter(new WrittenMap()
                .With("classname", "light", "targetname", "stairs", "style", "33", "spawnflags", "1")
                .With("classname", "light", "targetname", "stairs", "style", "33")
                .With("classname", "light", "targetname", "hall", "style", "34")
                .With("classname", "light", "targetname", "hall", "style", "34", "spawnflags", "1"));

            Assert.That(level.Lights.Out, Is.EquivalentTo(new[] { 34 }));
        }

        [Test]
        public void ALampThatFlickersCannotBeOut() =>
            Assert.That(
                Enter(new WrittenMap().With(
                    "classname", "light", "targetname", "stairs", "style", "10", "spawnflags", "1")).Lights.Out,
                Is.Empty);

        [TestCase("target_speaker", "1")]
        [TestCase("target_speaker", "16385")]
        [TestCase("clerk", "1")]
        [TestCase("func_train", "1")]
        public void OneWithTheFlagHums(string name, string flags) =>
            Assert.That(HumOf(name, flags, "places/drip.wav"), Is.EqualTo("places/drip.wav"));

        [TestCase("target_speaker", "0")]
        [TestCase("target_speaker", "2")]
        [TestCase("clerk", "0")]
        public void OneWithoutItDoesNot(string name, string flags) =>
            Assert.That(HumOf(name, flags, "places/drip.wav"), Is.Null);

        [Test]
        public void AHumIsWrittenAsInTheMap() =>
            Assert.That(HumOf("target_speaker", "1", "Ambient/Wind.WAV"), Is.EqualTo("Ambient/Wind.WAV"));

        [Test]
        public void OneWithoutASoundIsSilent() => Assert.That(HumOf("clerk", "1", string.Empty), Is.Null);

        [Test]
        public void ASoundThatComesAgainIsNoHum() =>
            Assert.That(HumOf("target_speaker", "1", "places/drip.wav", "wait", "4"), Is.Null);

        [Test]
        public void TheSoundsOfADoorAreNoHum() =>
            Assert.That(HumOf("func_door_rotating", "1", "a.wav;b.wav;c.wav"), Is.Null);

        [Test]
        public void TheWeatherIsThatOfTheMap() =>
            Assert.That(Enter(new WrittenMap("harbour")).Weather.Fog.Density, Is.EqualTo(7f));

        private static string HumOf(
            string name, string flags, string noise, string key = "message", string value = "hello") =>
            Enter(new WrittenMap().With(
                "classname", name, "model", name.StartsWith("func_") ? "*1" : string.Empty, "distance", "90",
                "spawnflags", flags, "noise", noise, key, value)).Find(2).Hum;

        private static Level Enter(WrittenMap map) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, new Arrival());
    }
}
