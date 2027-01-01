using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The file of a story alone (section 1 of the spec).</summary>
    internal sealed class StorySaveTests : StoryTestBase
    {
        private const string LINE = "map hall fromyard", COMMENT = "The Yard|Behind\u00e9|Party: Tam(7)";

        private const uint NOBODYS = 1500798241;

        // Where the head has its time.
        private const int TIME = 12;

        private static readonly DateTime WRITTEN =
            new DateTime(2001, 2, 3, 4, 5, 6, 789, DateTimeKind.Utc).AddTicks(1234);

        // The blocks of a story in the order of such a file.
        private static readonly (uint, uint)[] ORDER =
        {
            (PARTY, 654324), (PARTY, 654321), (PARTY, 654323), (PARTY, 654325), (PARTY, 654326), (DIALOGS, 1),
            (DIALOGS, 9), (DIALOGS, 10), (DIALOGS, 3), (DIALOGS, 11),
        };

        [Test]
        public void ItsHeadIsRead()
        {
            ISave save = Saves().Read(File(Head(83_004, WRITTEN, COMMENT, LINE)));

            Assert.That((save.Comment, save.Line, save.Played, save.Written),
                Is.EqualTo((COMMENT, LINE, 83_004L, (DateTime?)WRITTEN)));
            Assert.That(save.Written.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(save.MapName, Is.Null);
            Assert.That(save.Keys, Is.Empty);
            Assert.That(() => save.Level(MAP), Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void ItsStoryIsReadLikeThatOfALevel()
        {
            Story story = Saves().Read(File(
                Head(5, WRITTEN, COMMENT, LINE), StoryBlocks.Numbers(("crabs", 2f)), StoryBlocks.Text("who$", "Oda")))
                .Story();

            Assert.That(story.Variables.Number("crabs"), Is.EqualTo(2f));
            Assert.That(story.Variables.Text("who$"), Is.EqualTo("Oda"));
            Assert.That(story.Played, Is.EqualTo(5));
            Assert.That(story.Gone.All, Is.Empty);
        }

        [Test]
        public void EachStoryOfASaveIsItsOwn()
        {
            ISave save = Saves().Read(File(Head(5, WRITTEN, COMMENT, LINE), StoryBlocks.Numbers(("crabs", 2f))));

            save.Story().Variables.Set("crabs", 9);

            Assert.That(save.Story().Variables.Number("crabs"), Is.EqualTo(2f));
        }

        [Test]
        public void TheSaveOfALevelHasNeitherLineNorTime()
        {
            ISave save = Read(SaveOf());

            Assert.That((save.Line, save.Written), Is.EqualTo(((string)null, (DateTime?)null)));
        }

        [Test]
        public void ItIsWrittenAsItIsRead()
        {
            Story story = Lived();

            byte[] plain = Unpacked(Written(story));

            byte[] head = Head(83_004, WRITTEN, COMMENT, LINE);
            Assert.That(plain.Take(head.Length), Is.EqualTo(head));
            (uint, uint)[] kinds = Kinds(plain, head.Length);
            Assert.That(kinds.Distinct(), Is.EqualTo(ORDER.Where(kinds.Contains)));
            Assert.That(kinds.Count(one => one == (PARTY, 654326u)), Is.EqualTo(9));
            Story again = Saves().Read(Written(story)).Story();
            Assert.That(again.Variables.Number("crabs"), Is.EqualTo(2f));
            Assert.That(again.Party.Members.Single().Name, Is.EqualTo("Tam"));
        }

        [Test]
        public void WhatIsOfTheLevelIsNotInIt()
        {
            Story story = Lived();
            story.Open.Files.Add("harbour");
            story.Open.Put(3, new OpenWindow(10005, 7));
            story.Pairs.Add(new ClassPair("crab", "gull", "harbour 5:0001"));

            byte[] plain = Unpacked(Written(story));

            (uint, uint)[] kinds = Kinds(plain, Head(83_004, WRITTEN, COMMENT, LINE).Length);
            Assert.That(kinds.Except(ORDER), Is.Empty);
        }

        [Test]
        public void AllThatTheStoryHasOfTheTwoIsInIt()
        {
            Story story = Lived();
            story.Variables.Set("who$", "Oda");
            var waiting = new WaitingParty(1) { Leader = "Oda" };
            waiting.Members.Add("Oda");
            story.Party.Others.Add(new Member("Oda"));
            story.Party.Waiting.Add(waiting);

            Assert.That(KindsOf(story).Distinct(), Is.EqualTo(ORDER));
        }

        [Test]
        public void OfWhatNobodyKnowsOnlyThatOfTheTwoIsInIt()
        {
            byte[] some = { 1, 2, 3 };
            Story story = Read((PARTY, 99, some), (DIALOGS, 98, some), (NOBODYS, 1, some));
            Assert.That(story.Unread, Has.Count.GreaterThanOrEqualTo(3));

            (uint, uint)[] kinds = KindsOf(story);

            Assert.That(kinds, Has.Member((PARTY, 99u)).And.Member((DIALOGS, 98u)));
            Assert.That(kinds.Select(one => one.Item1).Distinct(), Is.EquivalentTo(new[] { PARTY, DIALOGS }));
        }

        [TestCase("Tam", "Tam Oda Bo")]
        [TestCase("Oda", "Oda Tam Bo")]
        [TestCase("Bo", "Bo Tam Oda")]
        public void TheLeaderStandsFirstAndTheOthersKeepTheirOrder(string leader, string order)
        {
            Story story = LedBy(leader);

            Party again = Saves().Read(Written(story)).Story().Party;

            Assert.That(NamesOf(again), Is.EqualTo(order.Split(' ')));
            Assert.That(again.Leader.Name, Is.EqualTo(leader));
            Assert.That(NamesOf(story.Party), Is.EqualTo(new[] { "Tam", "Oda", "Bo" }), "The party itself stays.");
        }

        [Test]
        public void WithALevelAllKeepTheirOrder()
        {
            byte[] file = Saves().Write(LedBy("Bo"), Read(SaveOf()).Level(MAP), COMMENT);

            Party again = Saves().Read(file).Story().Party;

            Assert.That(NamesOf(again), Is.EqualTo(new[] { "Tam", "Oda", "Bo" }));
            Assert.That(again.Leader.Name, Is.EqualTo("Bo"));
        }

        [Test]
        public void DevicesGetTheirInsidesBeforeItIsWritten()
        {
            Story story = Lived();
            story.Party.Things.Add(new Thing("Lantern"));

            Story again = Saves().Read(Written(story)).Story();

            Assert.That(again.Party.Things.Single().Find(OwnValue.INSIDE)?.Bytes, Is.EqualTo(Lanterns.INSIDE));
            Assert.That(again.Bugs.Petals, Is.EqualTo(1));
        }

        [Test]
        public void WhatIsGoneStandsBehindAllElseWhenItIsWanted()
        {
            Story story = Lived();
            story.Gone.All.Add(new GoneThings(17, "targetname", "crate"));
            story.Gone.All.Add(new GoneThings(4, "targetname", "gate"));
            Level level = Read(SaveOf()).Level(MAP);
            byte[] without = Unpacked(Written(story));

            byte[] file = Saves().Write(story, level, COMMENT, LINE, WRITTEN, keepsGone: true);

            byte[] plain = Unpacked(file);
            Assert.That(plain.Take(without.Length), Is.EqualTo(without), "The rest is what it was.");
            Assert.That(Kinds(plain, without.Length), Is.EqualTo(new[] { (GAME, 7u), (GAME, 7u) }));
            Assert.That(
                Saves().Read(file).Story().Gone.All.Select(one => (one.Map, one.Key, one.Value)),
                Is.EqualTo(new[] { (17u, "targetname", "crate"), (4u, "targetname", "gate") }));
            Assert.That(Saves().Read(Written(story)).Story().Gone.All, Is.Empty);
        }

        [Test]
        public void ALongCommentStaysWhole()
        {
            string comment = "The Yard|" + new string('b', 900);
            byte[] file = Saves().Write(Lived(), Read(SaveOf()).Level(MAP), comment, LINE, WRITTEN);

            Assert.That(Saves().Read(file).Comment, Is.EqualTo(comment));
        }

        [Test]
        public void AStoryThatWasReadFromItIsWrittenTheSame()
        {
            byte[] first = Written(Lived());

            Assert.That(Unpacked(Written(Saves().Read(first).Story())), Is.EqualTo(Unpacked(first)));
        }

        [TestCase(0)]
        [TestCase(6)]
        [TestCase(30)]
        public void OneThatEndsTooSoonIsBroken(int length)
        {
            byte[] head = Head(5, WRITTEN, COMMENT, LINE);

            Assert.That(
                () => Saves().Read(File(head.Take(length).ToArray())), Throws.InstanceOf<InvalidDataException>());
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(20)]
        public void SoIsOneThatEndsWithinABlock(int missing)
        {
            byte[] plain = Unpacked(File(Head(5, WRITTEN, COMMENT, LINE), StoryBlocks.Numbers(("crabs", 2f))));

            Assert.That(
                () => Saves().Read(File(plain.Take(plain.Length - missing).ToArray())),
                Throws.InstanceOf<InvalidDataException>());
        }

        [TestCase(-1L)]
        [TestCase(long.MaxValue)]
        public void SoIsOneOfATimeThatCannotBe(long time)
        {
            byte[] head = Head(5, WRITTEN, COMMENT, LINE);
            BitConverter.GetBytes(time).CopyTo(head, TIME);

            Assert.That(() => Saves().Read(File(head)), Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void OneOfAnotherKindIsBroken()
        {
            byte[] head = Head(5, WRITTEN, COMMENT, LINE);
            head[4] = 2;

            Assert.That(() => Saves().Read(File(head)), Throws.InstanceOf<InvalidDataException>());
        }

        private ISaves Saves() => SavesUnderTest.Create(Parts);

        private static Story Lived()
        {
            var story = new Story { Played = 83_004 };
            story.Variables.Set("crabs", 2);
            var tam = new Member("Tam") { Level = 7 };
            story.Party.Members.Add(tam);
            story.Party.Leader = tam;
            return story;
        }

        // Tam, Oda and Bo joined in this order.
        private static Story LedBy(string leader)
        {
            Story story = Lived();
            story.Party.Members.Add(new Member("Oda"));
            story.Party.Members.Add(new Member("Bo"));
            story.Party.Leader = story.Party.Find(leader);
            return story;
        }

        private static string[] NamesOf(Party party) => party.Members.Select(one => one.Name).ToArray();

        private byte[] Written(Story story)
        {
            Level level = Read(SaveOf()).Level(MAP);
            return Saves().Write(story, level, COMMENT, LINE, WRITTEN);
        }

        private (uint, uint)[] KindsOf(Story story) =>
            Kinds(Unpacked(Written(story)), Head(83_004, WRITTEN, COMMENT, LINE).Length);

        private static byte[] Head(int played, DateTime written, string comment, string line)
        {
            long time = written.ToFileTimeUtc();
            return Encoding.ASCII.GetBytes("ASV2").Concat(BitConverter.GetBytes(1))
                .Concat(BitConverter.GetBytes(played)).Concat(BitConverter.GetBytes(time))
                .Concat(WrittenSave.Text(comment)).Concat(WrittenSave.Text(line)).ToArray();
        }

        private static byte[] File(byte[] head, params (uint Module, uint Kind, byte[] Bytes)[] blocks)
        {
            using var packed = new MemoryStream();
            using (var gzip = new GZipStream(packed, CompressionLevel.Fastest, true))
            {
                gzip.Write(head, 0, head.Length);
                foreach ((uint module, uint kind, byte[] bytes) in blocks)
                {
                    byte[] block = BitConverter.GetBytes(module).Concat(BitConverter.GetBytes(kind))
                        .Concat(BitConverter.GetBytes(bytes.Length)).Concat(bytes).ToArray();
                    gzip.Write(block, 0, block.Length);
                }
            }

            return packed.ToArray();
        }

        private static byte[] Unpacked(byte[] file)
        {
            using var gzip = new GZipStream(new MemoryStream(file), CompressionMode.Decompress);
            using var all = new MemoryStream();
            gzip.CopyTo(all);
            return all.ToArray();
        }

        private static (uint, uint)[] Kinds(byte[] plain, int from)
        {
            var kinds = new List<(uint, uint)>();
            for (int at = from; at < plain.Length; at += 12 + BitConverter.ToInt32(plain, at + 8))
            {
                kinds.Add((BitConverter.ToUInt32(plain, at), BitConverter.ToUInt32(plain, at + 4)));
            }

            return kinds.ToArray();
        }
    }
}
