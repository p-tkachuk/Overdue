using System;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Blocks of the party that are not as they should be make a file no save, and odd words in a story do not.</summary>
    internal sealed class PartyBrokenTests : SavedPartyTestBase
    {
        [Test]
        public void ABrokenBlockIsNoSave()
        {
            static (uint, uint, byte[]) Things(params object[] all) =>
                PartyBlocks.Party(0, 0, 0, PartyBlocks.Row(all), string.Empty, 0);
            static (uint, uint, byte[]) Member(params object[] all) =>
                PartyBlocks.Party(0, 1, PartyBlocks.Row(all), 0, 0, "Anna", 0);
            var broken = new (string What, (uint, uint, byte[]) Block)[]
            {
                ("no money", PartyBlocks.Party()),
                ("no quests", PartyBlocks.Party(0, 0, 0, 0, string.Empty)),
                ("fewer members than none", PartyBlocks.Party(0, -1, 0, 0, string.Empty, 0)),
                ("more others than there can be", PartyBlocks.Party(0, 0, 1000000000, 0, string.Empty, 0)),
                ("a name that goes beyond the end", PartyBlocks.Party(0, 0, 0, 0, 5, new byte[] { 65 })),
                ("a name shorter than nothing", PartyBlocks.Party(0, 0, 0, 0, -5, 0)),
                ("a battle without its byte",
                    PartyBlocks.Party(0, 0, 0, 0, string.Empty, PartyBlocks.FOUGHT, 1, "crabs")),
                ("too few figures", Member("Anna", 0, 88, new byte[88], 0, 0, 0f, 0f, 0f)),
                ("too many figures", Member("Anna", 0, 96, new byte[96], 0, 0, 0f, 0f, 0f)),
                ("a value of no kind", Things(1, "Rope", 1, PartyBlocks.OWN, 1, 4, "oil", 1)),
                ("a value of no kind, as long as one of bytes",
                    Things(1, "Rope", 1, PartyBlocks.OWN, 1, 4, "oil", 1, new byte[268])),
                ("fewer values than none", Things(1, "Rope", 1, PartyBlocks.OWN, -1)),
                ("too little inside",
                    PartyBlocks.Party(0, 0, 0, 1, "Rope", 1, PartyBlocks.OWN, 1, 3, "inside", 1, new byte[267])),
                ("shops without their number", (PARTY, PartyBlocks.SHOPS, PartyBlocks.Row(1, 0))),
                ("a shop that ends before", PartyBlocks.Shops(1, 0, "Chandler", (byte)1)),
                ("waiting without the number played", PartyBlocks.Waiting((byte)1)),
                ("waiting without a number", PartyBlocks.Waiting((byte)1, (byte)0, "Anna 1 2 3", "Anna")),
                ("waiting without words", PartyBlocks.Waiting((byte)1, (byte)0, string.Empty, "Anna")),
                ("waiting at two numbers", PartyBlocks.Waiting((byte)1, (byte)0, "1 Anna 1 2", "Anna")),
                ("waiting at four numbers", PartyBlocks.Waiting((byte)1, (byte)0, "1 Anna 1 2 3 4", "Anna")),
                ("waiting at a word", PartyBlocks.Waiting((byte)1, (byte)0, "1 Anna 1 two 3", "Anna")),
                ("worth too short", (PARTY, PartyBlocks.WORTH, PartyBlocks.Row((byte)2, 1f, new byte[252]))),
                ("worth too long", (PARTY, PartyBlocks.WORTH, PartyBlocks.Row((byte)2, 1f, new byte[254]))),
                ("worth of nothing", (PARTY, PartyBlocks.WORTH, new byte[258])),
                ("worth of too much", (PARTY, PartyBlocks.WORTH, PartyBlocks.Row((byte)10, new byte[257]))),
                ("no bugs", (PARTY, PartyBlocks.BOX, new byte[] { 1, 2, 3 })),
            };

            Assert.That(broken.Select(one => HowRead(one.What, one.Block)).Where(how => how != null), Is.Empty);
        }

        [Test]
        public void WhatWasWrittenCanAlwaysBeRead()
        {
            UnpackedSave written = Write(story =>
            {
                Party party = story.Party;
                var odd = new Member(string.Empty) { Health = -1f, Level = -3 };
                odd.Skills.Add("\"Net\" 7");
                odd.Worn.Add(new Thing("two\nlines", -4));
                odd.Worn[0].Own.Add(new OwnValue("caf\u00e9", string.Empty));
                party.Members.Add(odd);
                party.Leader = odd;
                party.Waiting.Add(new WaitingParty(7) { Leader = null });
                party.Waiting[0].Members.Add("Anna");
                story.Quests.All.Add(new Quest(string.Empty));
                story.Shops.All.Add(new Shop(string.Empty));
                story.Fought.Add(new FoughtBattle(string.Empty, true));
            });

            Story read = SavesUnderTest.Create(Parts).Read(WrittenSave.Pack(written.Bytes)).Story();

            Member again = read.Party.Leader;
            Assert.That((again.Name, again.Health, again.Level, again.Skills[0]), Is.EqualTo(("", -1f, -3, "\"Net\" 7")));
            Assert.That((again.Worn[0].Name, again.Worn[0].Count, again.Worn[0].Own[0].Key), Is.EqualTo(("two\nlines", -4, "caf\u00e9")));
            Assert.That((read.Party.Waiting.Count, read.Quests.All.Count, read.Shops.All.Count, read.Fought.Count),
                Is.EqualTo((1, 1, 1, 1)));
            Assert.That(read.Party.Waiting[0].Leader, Is.Null.Or.Empty);
        }

        [Test]
        public void AListAsLongAsCanBeIsNoSave()
        {
            const int MOST = int.MaxValue;
            byte[] member = PartyBlocks.Row("Anna", 0, PartyBlocks.NO_FIGURES);
            var blocks = new[]
            {
                PartyBlocks.Party(0, 0, 0, MOST, "Rope", 1), PartyBlocks.Party(0, MOST, member),
                PartyBlocks.Party(0, 1, "Anna", MOST), PartyBlocks.Party(0, 1, member, MOST),
                PartyBlocks.Party(0, 1, member, 0, MOST),
                PartyBlocks.Party(0, 0, 0, 1, "Rope", 1, PartyBlocks.OWN, MOST),
                PartyBlocks.Party(0, 0, 0, 0, string.Empty, PartyBlocks.FOUGHT, MOST),
                PartyBlocks.Party(0, 0, 0, 0, string.Empty, MOST), PartyBlocks.Party(0, 0, 0, 0, MOST, "x"),
                PartyBlocks.Shops(MOST),
            };

            Assert.That(blocks.Select((one, index) => HowRead($"block {index}", one)).Where(how => how != null), Is.Empty);
        }

        [Test]
        public void OddWordsMakeASaveThatCanBeRead()
        {
            UnpackedSave written = Write(story =>
            {
                foreach (string name in new[] { "7th", "-x", "two words", string.Empty })
                {
                    var party = new WaitingParty(1)
                    {
                        Leader = name, Place = new Vector3(float.NaN, float.PositiveInfinity, -12f),
                    };
                    party.Members.Add(name);
                    party.Members.Add("Bo");
                    story.Party.Waiting.Add(party);
                }

                var shop = new Shop("Chandler");
                for (int type = 0; type < 300; type++)
                {
                    shop.Refused.Add("weapon");
                }

                story.Shops.All.Add(shop);
                story.Shops.All.Add(new Shop("Mast"));
            });

            Story read = SavesUnderTest.Create(Parts).Read(WrittenSave.Pack(written.Bytes)).Story();

            Assert.That(read.Party.Waiting.Select(one => string.Join("|", one.Members)), Is.EqualTo(new[] { "Bo", "Bo", "Bo", "Bo" }));
            Assert.That(read.Party.Waiting.Select(one => one.Place), Is.All.EqualTo(new Vector3(0f, 0f, -12f)));
            Assert.That(read.Shops.All.Select(one => (one.Name, one.Refused.Count)), Is.EqualTo(new[] { ("Chandler", 255), ("Mast", 0) }));
        }

        // Null when it is refused as it should be.
        private string HowRead(string what, (uint, uint, byte[]) block)
        {
            try
            {
                SavesUnderTest.Create(Parts).Read(SaveOf(block).File());
                return what + " was read";
            }
            catch (InvalidDataException)
            {
                return null;
            }
            catch (Exception other)
            {
                return $"{what} threw {other.GetType().Name}";
            }
        }
    }
}
