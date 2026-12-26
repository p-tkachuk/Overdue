using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the party owns together: money, things, bugs, quests, and the battles that it has fought.</summary>
    internal sealed class PartyThingTests : SavedPartyTestBase
    {
        private static readonly byte[] INSIDE = Enumerable.Range(0, 268).Select(one => (byte)one).ToArray();

        // One value of each kind, some with keys that nobody knows.
        private static readonly byte[] LANTERN = PartyBlocks.Row(
            "Lantern", 1, PartyBlocks.OWN, 4, 2, "host_name", "Old Glim", 3, "mystech_host", 9, INSIDE, 1, "wick", 0.25f, 0, "oil", -3);

        private static readonly (uint, uint, byte[]) BLOCK = PartyBlocks.Party(
            4200, 0, 0, 3, "Rope", 12, LANTERN, "Rope", 1, string.Empty, PartyBlocks.FOUGHT, 2, "crabs", (byte)0, "gulls", (byte)1,
            2, "Find the cook", 1, PartyBlocks.OWN, 3, 0, "quest_completed", 1, 2, "quest_child0", "Ask in the kitchen",
            2, "quest_child1", "Look below deck", "Ask in the kitchen", 1, PartyBlocks.OWN, 1, 0, "quest_completed", 0);

        [Test]
        public void MoneyAndThingsAreRead()
        {
            Party party = Read(BLOCK).Party;

            Assert.That(party.Money, Is.EqualTo(4200));
            Assert.That(party.Things.Select(one => (one.Name, one.Count, one.Own.Count)),
                Is.EqualTo(new[] { ("Rope", 12, 0), ("Lantern", 1, 4), ("Rope", 1, 0) }));
            Assert.That(party.Unread, Is.Null);
        }

        [Test]
        public void ValuesOfAThingsOwnAreReadInTheirOrder()
        {
            IList<OwnValue> own = Read(BLOCK).Party.Things[1].Own;

            Assert.That(own.Select(one => (one.Key, one.Kind)), Is.EqualTo(new[]
            {
                ("host_name", OwnKind.Text), ("mystech_host", OwnKind.Bytes), ("wick", OwnKind.Number), ("oil", OwnKind.Whole),
            }));
            Assert.That((own[0].Text, own[1].Whole, own[2].Number, own[3].Whole), Is.EqualTo(("Old Glim", 9, 0.25f, -3)));
            Assert.That(own[1].Bytes, Is.EqualTo(INSIDE));
        }

        [Test]
        public void MuchOfEverythingStaysAsItIs()
        {
            byte[] anna = PartyBlocks.Row(
                "Anna", 0, PartyBlocks.NO_FIGURES, 2, "Whistle", "Whistle", 2, "swim", 1f, "swim", 2f, 0f, 0f, 0f);
            (uint, uint, byte[]) block = PartyBlocks.Party(2000000, 1, anna, 0, 2, "Rope", 70000, "Rope", -4, "Anna", 0);

            Assert.That(Again(block), Is.EqualTo(block.Item3));
        }

        [Test]
        public void BattlesAreRead() => Assert.That(Read(BLOCK).Fought.Select(one => (one.Name, one.IsRepeated)),
            Is.EqualTo(new[] { ("crabs", false), ("gulls", true) }));

        [Test]
        public void QuestsAreRead()
        {
            IList<Quest> quests = Read(BLOCK).Quests.All;

            Assert.That(quests.Select(one => (one.Name, one.IsDone)),
                Is.EqualTo(new[] { ("Find the cook", true), ("Ask in the kitchen", false) }));
            Assert.That(quests[0].Parts, Is.EqualTo(new[] { "Ask in the kitchen", "Look below deck" }));
            Assert.That(quests[1].Parts, Is.Empty);
        }

        [Test]
        public void AllOfItIsWrittenForAStoryThatBeganHere()
        {
            byte[] party = Only(Write(story =>
            {
                story.Party.Money = 4200;
                var lantern = new Thing("Lantern");
                lantern.Own.Add(new OwnValue("host_name", "Old Glim"));
                lantern.Own.Add(new OwnValue(OwnValue.INSIDE, 9, INSIDE));
                lantern.Own.Add(new OwnValue("wick", 0.25f));
                lantern.Own.Add(new OwnValue("oil", -3));
                foreach (Thing thing in new[] { new Thing("Rope", 12), lantern, new Thing("Rope") })
                {
                    story.Party.Things.Add(thing);
                }

                story.Fought.Add(new FoughtBattle("crabs", false));
                story.Fought.Add(new FoughtBattle("gulls", true));
                var cook = new Quest("Find the cook") { IsDone = true };
                cook.Parts.Add("Ask in the kitchen");
                cook.Parts.Add("Look below deck");
                story.Quests.All.Add(cook);
                story.Quests.All.Add(new Quest("Ask in the kitchen"));
            }), PartyBlocks.MEMBERS);

            Assert.That(party, Is.EqualTo(BLOCK.Item3));
        }

        [Test]
        public void WhatStandsBehindTheQuestsComesOutAgain()
        {
            (uint, uint, byte[]) block = PartyBlocks.Party(7, 0, 0, 0, string.Empty, 0, new byte[] { 0, 0, 1, 0, 0 });

            Assert.That(Read(block).Party.Unread, Is.Not.Null);
            Assert.That(Again(block), Is.EqualTo(block.Item3));
        }

        [Test]
        public void TheBugsAreThoseOfTheirPart()
        {
            Assert.That(Read(PartyBlocks.Box(5)).Bugs.Petals, Is.EqualTo(5));
            Assert.That(Only(Write(story => story.Bugs.Petals = 6), PartyBlocks.BOX), Is.EqualTo(PetalsAlone.BlockOf(6)));
        }

        [Test]
        public void DevicesGetTheirInsidesBeforeAnythingIsWritten()
        {
            var story = new Story();
            story.Party.Things.Add(new Thing("Lantern"));
            var bo = new Member("Bo");
            bo.Worn.Add(new Thing("Lantern"));
            story.Party.Others.Add(bo);

            UnpackedSave written = Write(story);

            byte[] lantern = PartyBlocks.Row("Lantern", 1, PartyBlocks.OWN, 1, 3, "mystech_host", 77, Lanterns.INSIDE);
            Assert.That(Only(written, PartyBlocks.MEMBERS), Is.EqualTo(PartyBlocks.Row(
                0, 0, 1, "Bo", 1, lantern, PartyBlocks.NO_FIGURES, 0, 0, 0f, 0f, 0f, 1, lantern, string.Empty, 0)));
            Assert.That(Only(written, PartyBlocks.BOX), Is.EqualTo(PetalsAlone.BlockOf(2)));
            Assert.That(Write(story).Bytes, Is.EqualTo(written.Bytes));
        }

        [Test]
        public void ThingsOfTwoStoriesAreNotTheSame()
        {
            Overdue.Saves.ISave save = Read(SaveOf(BLOCK));
            Story first = save.Story();
            first.Party.Things[0].Count = 99;
            first.Party.Things[1].Own.Clear();
            first.Quests.All[0].Parts.Clear();
            first.Quests.All[0].IsDone = false;

            Story second = save.Story();

            Assert.That((second.Party.Things[0].Count, second.Party.Things[1].Own.Count), Is.EqualTo((12, 4)));
            Assert.That((second.Quests.All[0].Parts.Count, second.Quests.All[0].IsDone), Is.EqualTo((2, true)));
        }
    }
}
