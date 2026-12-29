using NUnit.Framework;
using Overdue.Settings;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Our mend of names that the game's data misspells, which is off until it is turned on.</summary>
    public sealed class SoundNameTests
    {
        private SoundDisk disk;
        private Choices choices;
        private ISoundFiles files;

        [SetUp]
        public void SetUp()
        {
            disk = new SoundDisk();
            choices = new Choices { MendsMissingSounds = true };
            files = SoundsUnderTest.CreateFiles(disk, choices);
        }

        [TestCase("maps/mac/mac_bigdoor_loop.wav", "sound/maps/mac/mac_bigdoors_loop.wav")]
        [TestCase("\\Maps\\MAC\\Mac_BigDoor_Stop.wav", "sound/maps/mac/mac_bigdoors_stop.wav")]
        [TestCase("global/roomtone_beep_05.wav", "sound/maps/mac/mac_roomtone_beep_05.wav")]
        [TestCase("../music/mp3/sender/sscoolsite30.wav", "music/mp3/sender/sscoolsite3.wav")]
        [TestCase(
            "battle/monster_kor_knightb/monster_kor_knightb_pain.wav",
            "sound/battle/monster_kor_knighta/monster_kor_knighta_pain.wav")]
        public void AMisspeltNameMeansTheFileThatIsThere(string name, string path)
        {
            disk.Files[path] = SoundFileTests.Wave(1);
            Assert.That(files.Read(name).Name, Is.EqualTo(path).IgnoreCase);

            choices.MendsMissingSounds = false;
            Assert.That(files.Read(name), Is.Null, "without the choice");
        }

        [Test]
        public void AFileOfThatNameGoesFirst()
        {
            disk.Files["sound/maps/veh/veh_hovering1.wav"] = SoundFileTests.Wave(1);
            disk.Files["maps/veh/veh_hovering2.wav"] = SoundFileTests.Wave(1);
            Assert.That(
                files.Read("maps/veh/veh_hovering2").Name, Is.EqualTo("maps/veh/veh_hovering2.wav").IgnoreCase);
        }

        [TestCase("maps/mac/mac_bigdoor_loop.wav")]
        [TestCase("maps/mac/mac_smalldoor_loop.wav")]
        [TestCase("")]
        public void WhatIsNotThereStaysSilent(string name)
        {
            disk.Files["sound/maps/mac/mac_bigdoors_stop.wav"] = SoundFileTests.Wave(1);
            Assert.That(files.Read(name), Is.Null);
        }
    }
}
