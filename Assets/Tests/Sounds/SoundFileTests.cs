using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Which file a name means, and what is read from it.</summary>
    public sealed class SoundFileTests
    {
        private SoundDisk disk;
        private ISoundFiles files;

        [SetUp]
        public void SetUp()
        {
            disk = new SoundDisk();
            files = SoundsUnderTest.CreateFiles(disk);
        }

        [TestCase("doors/creak.wav", "sound/doors/creak.wav")]
        [TestCase("doors/creak", "sound/doors/creak.wav")]
        [TestCase("Doors\\CREAK.WAV", "sound/doors/creak.wav")]
        [TestCase("/doors//creak", "sound/doors/creak.wav")]
        [TestCase("sound/doors/creak.wav", "sound/doors/creak.wav")]
        [TestCase("band/waltz.wav", "music/band/waltz.wav")]
        [TestCase("../music/band/waltz.wav", "music/band/waltz.wav")]
        [TestCase("band/../band/waltz", "music/band/waltz.wav")]
        [TestCase("games/dice.wav", "games/dice.wav")]
        [TestCase("doors/creak.wav.old", "sound/doors/creak.wav.old")]
        public void ANameMeansAFile(string name, string path)
        {
            foreach (string one in new[]
            {
                "sound/doors/creak.wav", "music/band/waltz.wav", "games/dice.wav", "sound/doors/creak.wav.old",
            })
            {
                disk.Files[one] = Wave(1);
            }

            Assert.That(files.Read(name).Name, Is.EqualTo(path).IgnoreCase);
        }

        [Test]
        public void TheFirstFolderCounts()
        {
            disk.Files["tick.wav"] = Wave(1);
            Assert.That(files.Read("tick").Name, Is.EqualTo("tick.wav").IgnoreCase);
            disk.Files["music/tick.wav"] = Wave(1);
            Assert.That(files.Read("tick").Name, Is.EqualTo("music/tick.wav").IgnoreCase);
            disk.Files["sound/tick.wav"] = Wave(1);
            Assert.That(files.Read("tick").Name, Is.EqualTo("sound/tick.wav").IgnoreCase);
        }

        [TestCase("tock")]
        [TestCase("tick.mp3")]
        [TestCase("../../tick.wav")]
        [TestCase("c:/sound/tick.wav")]
        [TestCase("sound/tick:1.wav")]
        [TestCase("")]
        [TestCase("/")]
        [TestCase("..")]
        public void AnotherNameMeansNone(string name)
        {
            disk.Files["sound/tick.wav"] = Wave(1);
            disk.Files["tick.wav"] = Wave(1);
            Assert.That(files.Read(name), Is.Null);
        }

        [Test]
        public void AWaveHasItsSamples()
        {
            disk.Files["sound/tick.wav"] = Wave(3, 0, 16384, -32768, 8192);
            Sound sound = files.Read("tick");
            Assert.That(sound.Samples, Is.EqualTo(new[] { 0f, 0.5f, -1f, 0.25f }));
            Assert.That((sound.Rate, sound.Channels), Is.EqualTo((3, 1)));
            Assert.That(sound.Seconds, Is.EqualTo(4f / 3f).Within(0.0001f));
            Assert.That(sound.Packed, Is.Null);
            Assert.That(sound.Place, Is.Null);
        }

        [Test]
        public void AWaveOfEightBitsHasItsMiddleAt128()
        {
            byte[] file = Wave(3, unchecked((short)0x8040), unchecked((short)0xC000));
            file[34] = 8;
            disk.Files["sound/tick.wav"] = file;
            Assert.That(files.Read("tick").Samples, Is.EqualTo(new[] { -0.5f, 0f, -1f, 0.5f }));
        }

        [Test]
        public void WhatIsBrokenIsSaid()
        {
            disk.Files["sound/empty.wav"] = Wave(3, Array.Empty<short>());
            disk.Files["sound/text.wav"] = new byte[100];
            disk.Files["sound/text.mp3"] = new byte[1000];
            Assert.Throws<InvalidDataException>(() => files.Read("empty"));
            Assert.Throws<InvalidDataException>(() => files.Read("text"));
            Assert.Throws<InvalidDataException>(() => files.Read("text.mp3"));
        }

        // The head of a frame of 44,100 samples a second and 128 kilobits, without and with a byte more; of one of
        // 22,050 and 64; and of one of 32,000 and 112. A frame has 1,152 samples, or 576 in the second version.
        [TestCase(0xFB, 0x90, 417, 100, 100 * 1152 / 44100f)]
        [TestCase(0xFA, 0x92, 418, 100, 100 * 1152 / 44100f)]
        [TestCase(0xF3, 0x80, 208, 50, 50 * 576 / 22050f)]
        [TestCase(0xFB, 0x88, 504, 30, 30 * 1152 / 32000f)]
        public void APackedSoundLastsAsLongAsItsFrames(int second, int third, int size, int count, float seconds)
        {
            var file = new List<byte>();
            for (int frame = 0; frame < count; frame++)
            {
                file.AddRange(new byte[] { 0xFF, (byte)second, (byte)third, 0xC4 });
                file.AddRange(Enumerable.Repeat((byte)0x55, size - 4));
            }

            file.AddRange(new byte[128]);
            disk.Files["sound/voice.mp3"] = file.ToArray();
            Sound sound = files.Read("voice.mp3");
            Assert.That(sound.Seconds, Is.EqualTo(seconds).Within(0.001f));
            Assert.That(sound.Samples, Is.Null);
            Assert.That(sound.Packed, Is.SameAs(disk.Files["sound/voice.mp3"]));
            Assert.That(sound.Place, Is.Null);
        }

        [Test]
        public void OneOnTheDiskIsLeftThere()
        {
            disk.Files["music/waltz.mp3"] = new byte[] { 0xFF, 0xFB, 0x90, 0xC4 }.Concat(new byte[413]).ToArray();
            disk.Loose.Add("music/waltz.mp3");
            Sound sound = files.Read("Waltz.MP3");
            Assert.That(sound.Place, Is.EqualTo("game/music/waltz.mp3").IgnoreCase);
            Assert.That(sound.Packed, Is.Null);
            Assert.That(sound.Seconds, Is.EqualTo(1152f / 44100f).Within(0.0001f));
        }

        internal static byte[] Wave(int rate, params short[] samples)
        {
            if (samples.Length == 0 && rate == 1)
            {
                samples = new short[] { 1 };
            }

            var file = new MemoryStream();
            using var writer = new BinaryWriter(file);
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + samples.Length * 2);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(samples.Length * 2);
            foreach (short sample in samples)
            {
                writer.Write(sample);
            }

            writer.Flush();
            return file.ToArray();
        }
    }
}
