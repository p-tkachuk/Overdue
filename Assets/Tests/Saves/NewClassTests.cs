using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What a class without a kind has in its new block: what happens to it, and its numbers.</summary>
    internal sealed class NewClassTests : NewTestBase
    {
        private const string FULL = "2042119225990399802000000999999070000010F1000046000000000000000F";

        [TestCase("func_ridebox", 2, 0, 0, 47, 0, 0)]
        [TestCase("func_areaportal", 0, 0, 0, 0, 0, 4)]
        [TestCase("func_fog", 0, 0, 0, 0, 0, 0)]
        [TestCase("func_particle", 0, 3, 0, 0, 0, 37)]
        [TestCase("spew", 0, 3, 0, 0, 0, 51)]
        [TestCase("func_rotating", 2, 0, 49, 0, 0, 50)]
        [TestCase("func_train", 2, 0, 57, 0, 0, 61)]
        [TestCase("lift_zone", 0, 0, 0, 0, 39, 0)]
        [TestCase("trigger_console", 0, 0, 0, 0, 65, 0)]
        [TestCase("trigger_changelevel", 0, 0, 0, 0, 70, 0)]
        [TestCase("trigger_push", 0, 0, 0, 0, 71, 0)]
        [TestCase("trigger_relay", 0, 0, 0, 0, 0, 72)]
        [TestCase("trigger_elevator", 0, 0, 0, 21, 0, 0)]
        [TestCase("path_corner", 0, 0, 0, 0, 38, 0)]
        [TestCase("path_grid_center", 0, 0, 0, 0, 0, 0)]
        [TestCase("info_party_start", 0, 0, 0, 0, 0, 0)]
        [TestCase("viewthing", 0, 0, 0, 0, 0, 0)]
        [TestCase("target_speaker", 0, 0, 0, 0, 0, 0)]
        public void ItSaysWhatHappens(string name, int moves, int stoppedBy, int inItsWay, int next, int touched, int used)
        {
            UnpackedSave.SavedNumbers one = Made("classname", name);

            Assert.That((one.Whole(204), one.Whole(196), one.Whole(1692), one.Whole(1696), one.Whole(1700), one.Whole(1704)),
                Is.EqualTo((moves, stoppedBy, inItsWay, next, touched, used)));
        }

        [TestCase("trigger_multiple", Stops.Zone, 35)]
        [TestCase("trigger_multiple", Stops.Nothing, 69)]
        [TestCase("trigger_once", Stops.Zone, 35)]
        [TestCase("trigger_once", Stops.Nothing, 69)]
        public void AZoneThatIsOffIsSwitchedOnByAUse(string name, Stops stops, int used)
        {
            UnpackedSave.SavedNumbers zone = Made(one => one.Stops = stops, "classname", name);

            Assert.That((zone.Whole(1700), zone.Whole(1704)), Is.EqualTo((36, used)));
        }

        [TestCase("31", 0)]
        [TestCase("32", 24)]
        public void OnlyALampOfItsOwnCanBeSwitched(string style, int used) =>
            Assert.That(Made(one => one.Mover = null, "classname", "light", "targetname", "lamp", "style", style).Whole(1704), Is.EqualTo(used));

        [TestCase("0", Stops.Body, 0, 74)]
        [TestCase("1", Stops.Nothing, 1, 0)]
        [TestCase("2", Stops.Nothing, 2, 74)]
        [TestCase("4", Stops.Nothing, 6, 74)]
        [TestCase("6", Stops.Body, 6, 74)]
        [TestCase("8", Stops.Nothing, 8, 74)]
        public void AWallIsUsedAsLongAsItCanChange(string flags, Stops stops, int written, int used)
        {
            UnpackedSave.SavedNumbers wall = Made(one => one.Stops = stops, "classname", "func_wall", "spawnflags", flags);

            Assert.That((wall.Whole(200), wall.Whole(1704)), Is.EqualTo((written, used)));
        }

        [TestCase("func_ridebox", NEXT)]
        [TestCase("trigger_elevator", NEXT)]
        [TestCase("trigger_multiple", 0f)]
        [TestCase("path_corner", 0f)]
        public void WhatWaitsForNothingBeginsWithTheNextTick(string name, float time) =>
            Assert.That(Made("classname", name).Float(1772), Is.EqualTo(time));

        [TestCase("trigger_multiple", null, 0.2f)]
        [TestCase("trigger_multiple", "3", 3f)]
        [TestCase("trigger_once", null, -1f)]
        [TestCase("trigger_console", "0", 0.1f)]
        [TestCase("trigger_console", "5", 5f)]
        [TestCase("path_corner", "5", -1f)]
        [TestCase("path_corner", null, -1f)]
        [TestCase("info_player_start", null, 0f)]
        public void AWaitOfNothingIsWhatItsClassHas(string name, string wait, float written) =>
            Assert.That(Made(wait == null ? new[] { "classname", name } : new[] { "classname", name, "wait", wait }).Float(1760),
                Is.EqualTo(written));

        [Test]
        public void ACornerWithATargetKeepsItsWait() =>
            Assert.That(Made("classname", "path_corner", "wait", "5", "target", "next").Float(1760), Is.EqualTo(5f));

        [TestCase("trigger_push", "90", 0f, 1f, 0f)]
        [TestCase("trigger_console", "-1", 0f, 0f, 1f)]
        [TestCase("trigger_changelevel", "-2", 0f, 0f, -1f)]
        [TestCase("trigger_push", "0", 1f, 0f, 0f)]
        [TestCase("trigger_relay", "90", 0f, 0f, 0f)]
        public void SomeZonesHaveADirection(string name, string angle, float x, float y, float z) =>
            Assert.That(Vector3.Distance(Made("classname", name, "angle", angle).Three(1884), new Vector3(x, y, z)),
                Is.LessThan(0.00001f));

        [TestCase(null, 1000f)]
        [TestCase("21", 21f)]
        public void AZoneThatPushesHasASpeed(string speed, float written) =>
            Assert.That(Made(speed == null ? new[] { "classname", "trigger_push" }
                : new[] { "classname", "trigger_push", "speed", speed }).Float(1724), Is.EqualTo(written));

        [TestCase("func_fog", 0x1000000)]
        [TestCase("func_particle", 0x10000000)]
        [TestCase("spew", 0x20000000)]
        public void FogAndSparksHaveTheirMessageTwice(string name, int bit)
        {
            UnpackedSave.SavedNumbers one = Made("classname", name, "message", FULL + "00");

            Assert.That((one.Whole(24), one.Whole(104)), Is.EqualTo((1, bit)));
            Assert.That(UnpackedSave.SavedNumbers.TextIn(one.Bytes, 2136, 65), Is.EqualTo(FULL));
        }

        [TestCase("func_fog", "0")]
        [TestCase("spew", "")]
        public void WithoutAMessageThereIsLittle(string name, string text)
        {
            UnpackedSave.SavedNumbers one = Made("classname", name);

            Assert.That((UnpackedSave.SavedNumbers.TextIn(one.Bytes, 2136, 65), one.Whole(20), one.Whole(32), one.Whole(24)),
                Is.EqualTo((text, 0, 0, 1)));
        }

        [TestCase("spew", "0", 0x10F)]
        [TestCase("spew", "33", 33)]
        [TestCase("func_particle", "0", 0x10F)]
        public void SparksHaveTwoNumbersOutOfTheirMessage(string name, string bits, int written)
        {
            UnpackedSave.SavedNumbers one = Made("classname", name, "message", FULL, "particleflags", bits);

            Assert.That((one.Whole(20), one.Whole(32)), Is.EqualTo((3, written)));
        }

        [TestCase("spew")]
        [TestCase("func_particle")]
        public void SparksWithoutAMessageHaveTheirFlags(string name)
        {
            UnpackedSave.SavedNumbers one = Made("classname", name, "particleflags", "33");

            Assert.That((one.Whole(20), one.Whole(32)), Is.EqualTo((0, 33)));
        }

        [TestCase("spew")]
        [TestCase("func_particle")]
        public void AllFourBytesOfTheSecondNumberCount(string name)
        {
            string message = FULL.Substring(0, 33) + "800000FF";

            Assert.That(Made("classname", name, "message", message).Bytes.Skip(32).Take(4), Is.EqualTo(new byte[] { 0xFF, 0, 0, 0x80 }));
        }

        [TestCase("0", "0", 0.5f, 1f)]
        [TestCase("1.5", "-1", 0.5f, 0f)]
        [TestCase("-1", "2.5", 0.5f, 2.5f)]
        [TestCase("1", "0.2", 1f, 0.2f)]
        public void ASpeakerHasItsLoudness(string loudness, string lost, float loud, float written)
        {
            UnpackedSave.SavedNumbers speaker = Made(
                "classname", "target_speaker", "noise", "a.wav", "volume", loudness, "attenuation", lost);

            Assert.That((speaker.Float(1740), speaker.Float(1744), speaker.Whole(256), speaker.Whole(1704)),
                Is.EqualTo((loud, written, 1, 54)));
        }

        [Test]
        public void HowFarASpeakerIsHeardCanBeInTwoWords() => Assert.That(
            Made("classname", "target_speaker", "noise", "a.wav", "min", "100", "max", "400", "force_2d", "1").Float(1744),
            Is.EqualTo(-400.25f));

        [TestCase("0", "1", 0, 0f)]
        [TestCase("7", "2", 53, 0f)]
        [TestCase("7", "1", 53, NEXT)]
        public void ASpeakerWithAPauseIsHeardAgain(string wait, string flags, int next, float time)
        {
            UnpackedSave.SavedNumbers speaker = Made(one => one.Mover = new Motion { IsOn = flags == "1" },
                "classname", "target_speaker", "noise", "a.wav", "wait", wait, "spawnflags", flags);

            Assert.That((speaker.Whole(1696), speaker.Float(1772), speaker.Whole(200)), Is.EqualTo((next, time, int.Parse(flags))));
        }

        [Test]
        public void ASpeakerThatWasSwitchedOffIsOff()
        {
            UnpackedSave.SavedNumbers speaker = Made(one => one.Mover = new Motion { IsOn = false },
                "classname", "target_speaker", "noise", "a.wav", "wait", "7", "spawnflags", "1");

            Assert.That((speaker.Float(1772), speaker.Whole(200)), Is.EqualTo((0f, 2)));
        }

        [Test]
        public void ASoundThatIsHeardHasTheLoudnessOfItsClass()
        {
            UnpackedSave.SavedNumbers speaker = Made(one =>
            {
                one.Mover = new Motion { IsOn = true };
                one.Hum = "a.wav";
            }, "classname", "target_speaker", "noise", "a.wav", "spawnflags", "1", "volume", "9");

            Assert.That((uint)speaker.Whole(72), Is.EqualTo(1 + 0x4000 + (127 << 16) + (63 << 24)));
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void AUseThatWaitsKnowsWhoItWas(bool isOfLeader, int number)
        {
            UnpackedSave.SavedNumbers waiting = Made(
                one => one.Mover = new Motion { Due = 533, IsOn = isOfLeader }, "classname", "waiting_use", "target", "gate");

            Assert.That((waiting.Text(1398), waiting.Text(998), waiting.Whole(1696), waiting.Float(1772), waiting.Whole(1648)),
                Is.EqualTo(("DelayedUse", "gate", 11, (float)(533 * 0.1), number)));
        }

        [Test]
        public void AUseThatWaitsWhereNobodyLeadsKnowsTheWorld()
        {
            UnpackedSave written = Written(level =>
            {
                Add(level, "classname", "waiting_use").Mover = new Motion { Due = 533, IsOn = true };
                level.Leader = null;
            });

            Assert.That(written.Entity(2).Whole(1648), Is.Zero);
        }

        [Test]
        public void TheSoundsOfTheLevelAreKnownAndNewOnesFollow()
        {
            var map = new SavedMap();

            UnpackedSave written = Written(map, new WrittenSave(map).WithSound(1, "x.wav").WithSound(3, "Old.wav"), level =>
            {
                Add(level, "classname", "target_speaker", "noise", "Wind\\new.wav");
                Add(level, "classname", "target_speaker", "noise", "old.wav").Hum = "last.wav";
                Add(level, "classname", "target_speaker", "noise", "last.wav");
            });

            Assert.That(Enumerable.Range(2, 3).Select(number => written.Entity(number).Whole(256)), Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That((written.Field(521), written.Field(523), written.Entity(3).Whole(72) & 255), Is.EqualTo(("Wind/new.wav", "last.wav", 4)));
        }
    }
}
