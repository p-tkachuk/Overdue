using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>The list of the scenes that the player has seen (section 6 of the spec).</summary>
    public sealed class SeenSceneTests
    {
        private const string LIST = "save/global/anoxcin.lst";

        [Test]
        public void TheGamesListAndOursAreOne()
        {
            using var stage = new FlowStage();
            stage.Files.All[LIST] = Packed(Record(300, "Last", "yard_end"), Record(5, "Old", "hall_old"));
            stage.Write(LIST, Packed(Record(5, "Kö", "hall_new"), Record(7, "Third", "a/b")));

            Assert.That(Seen(stage), Is.EqualTo(new[] { "5 Kö hall_new", "7 Third a/b", "300 Last yard_end" }));
        }

        [Test]
        public void ThereMayBeNoList()
        {
            using var stage = new FlowStage();

            Assert.That(stage.Flow.SeenScenes(), Is.Empty);
        }

        [Test]
        public void OfABrokenListTheWholeRecordsCount()
        {
            using var stage = new FlowStage();
            byte[] cut = Record(6, "Second", "hall_cut");
            stage.Files.All[LIST] = Packed(Record(5, "First", "hall_first"), cut.Take(cut.Length - 2).ToArray());
            stage.Write(LIST, new byte[] { 1, 2, 3 });

            Assert.That(Seen(stage), Is.EqualTo(new[] { "5 First hall_first" }));
        }

        [TestCase(-1)]
        [TestCase(int.MaxValue)]
        public void ALengthThatCannotBeEndsTheList(int length)
        {
            using var stage = new FlowStage();
            byte[] wrong = BitConverter.GetBytes(6).Concat(BitConverter.GetBytes(length)).Concat(new byte[9]).ToArray();
            stage.Files.All[LIST] = Packed(Record(5, "First", "hall_first"), wrong);

            Assert.That(Seen(stage), Is.EqualTo(new[] { "5 First hall_first" }));
        }

        [Test]
        public void AListThatAnotherProgramHasOpenIsNotLost()
        {
            using var stage = new FlowStage();
            stage.Files.All[LIST] = Packed(Record(300, "Last", "yard_end"));
            stage.Flow.Note(5, "First", "a");

            using (stage.Occupy(LIST))
            {
                Assert.That(Seen(stage), Is.EqualTo(new[] { "300 Last yard_end" }));
                stage.Flow.Note(7, "Third", "c");
                stage.Flow.SeenScenes();
            }

            Assert.That(Seen(stage), Is.EqualTo(new[] { "5 First a", "300 Last yard_end" }));
            Assert.That(stage.Written(), Is.EqualTo(new[]
            {
                LIST, "save/global/anoxsave5.sav", "save/global/anoxsave7.sav",
            }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ADamagedListOfOursStaysAsItIs(bool canBeUnpacked)
        {
            using var stage = new FlowStage();
            byte[] cut = Record(6, "Second", "hall_cut");
            byte[] damaged = canBeUnpacked
                ? Packed(Record(5, "First", "hall_first"), cut.Take(cut.Length - 2).ToArray()) : new byte[] { 1, 2, 3 };
            stage.Write(LIST, damaged);

            stage.Flow.Note(7, "Third", "c");

            Assert.That(Seen(stage), Is.EqualTo(canBeUnpacked ? new[] { "5 First hall_first" } : new string[0]));
            Assert.That(stage.Read(LIST), Is.EqualTo(damaged));
        }

        [Test]
        public void ASceneThatBeginsIsSavedAndListed()
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("mark", 8);
            stage.Write("save/somebody/anoxsave5.sav", new byte[] { 1 });
            stage.Write("save/global/photos/anoxsaveshot5.tga", new byte[] { 1 });

            stage.Flow.Note(20, "Then", "b");
            stage.Flow.Note(5, "First", "a");

            Assert.That(Seen(stage), Is.EqualTo(new[] { "5 First a", "20 Then b" }));
            Assert.That(stage.Read("save/global/anoxsave5.sav"), Is.EqualTo(FlowSaves.FileOf("yard", "First\na", 8)));
            Assert.That(stage.Written(), Is.EqualTo(new[]
            {
                LIST, "save/global/anoxsave20.sav", "save/global/anoxsave5.sav",
                "save/global/photos/anoxsaveshot5.tga", "save/somebody/anoxsave5.sav",
            }));
        }

        [Test]
        public void OurListHasOnlyWhatWeHaveNoted()
        {
            using var stage = new FlowStage();
            stage.Files.All[LIST] = Packed(Record(300, "Last", "yard_end"));

            stage.Flow.Note(5, "First", "a");
            stage.Flow.Note(5, "Übung", "b");
            stage.Flow.Note(3, "Third", "c");

            byte[] list = Record(3, "Third", "c").Concat(Record(5, "Übung", "b")).ToArray();
            using var file = new GZipStream(new MemoryStream(stage.Read(LIST)), CompressionMode.Decompress);
            using var plain = new MemoryStream();
            file.CopyTo(plain);
            Assert.That(plain.ToArray(), Is.EqualTo(list));
        }

        [TestCase(0)]
        [TestCase(-5)]
        [TestCase(999)]
        public void OnlySomeNumbersAreNoted(int number)
        {
            using var stage = new FlowStage();

            stage.Flow.Note(number, "First", "a");

            Assert.That(stage.Written(), Is.Empty);
        }

        [Test]
        public void TheHighestNumberIsNoted()
        {
            using var stage = new FlowStage();

            stage.Flow.Note(998, "First", "a");

            Assert.That(Seen(stage), Is.EqualTo(new[] { "998 First a" }));
        }

        [Test]
        public void WhatCannotBeSavedIsNotListed()
        {
            using var stage = new FlowStage();
            Directory.CreateDirectory(stage.Place("save/global/anoxsave5.sav"));
            using var without = new FlowStage(null);

            stage.Flow.Note(5, "First", "a");
            without.Flow.Note(5, "First", "a");

            Assert.That(stage.Flow.SeenScenes(), Is.Empty);
            Assert.That(without.Written(), Is.Empty);
        }

        private static IEnumerable<string> Seen(FlowStage stage) =>
            stage.Flow.SeenScenes().Select(scene => $"{scene.Number} {scene.Title} {scene.Script}");

        private static byte[] Record(int number, string title, string script) =>
            BitConverter.GetBytes(number).Concat(TextOf(title)).Concat(TextOf(script)).ToArray();

        private static IEnumerable<byte> TextOf(string text)
        {
            byte[] letters = GameText.ENCODING.GetBytes(text);
            return BitConverter.GetBytes(letters.Length).Concat(letters);
        }

        private static byte[] Packed(params byte[][] records)
        {
            using var file = new MemoryStream();
            using (var packed = new GZipStream(file, CompressionLevel.Fastest))
            {
                foreach (byte[] record in records)
                {
                    packed.Write(record, 0, record.Length);
                }
            }

            return file.ToArray();
        }
    }
}
