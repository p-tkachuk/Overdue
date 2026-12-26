using System.Linq;
using System.Text;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What experience is worth: nine blocks, made of one stretch.</summary>
    internal sealed class PartyWorthTests : SavedPartyTestBase
    {
        private static readonly float[] NUMBERS = { 2.5f, 3f, 4500f, 0.75f, 60f, 70f, 8.5f, 9.5f };

        // The name, its 0, what an older and longer name has left behind, and a last byte.
        private static readonly byte[] USED = Encoding.ASCII.GetBytes("Lower Deck\0ing Harbour\0").Concat(new byte[256])
            .Take(256).Append((byte)251).ToArray();

        [Test]
        public void EachNumberIsReadByItsByte()
        {
            LevelWorth worth = Read(PartyBlocks.Worth(USED, NUMBERS).Reverse().ToArray()).Worth;

            Assert.That((worth.Name, worth.Master, worth.Levels, worth.Experience), Is.EqualTo(("Lower Deck", 2.5f, 3f, 4500f)));
            Assert.That((worth.BattlesPart, worth.MonsterShares, worth.QuestShares), Is.EqualTo((0.75f, 60f, 70f)));
            Assert.That((worth.PerMonsterShare, worth.PerQuestShare), Is.EqualTo((8.5f, 9.5f)));
        }

        [Test]
        public void WhatStandsBehindTheNameComesOutAgain() => Assert.That(
            Of(WriteAgain(PartyBlocks.Worth(USED, NUMBERS)), PARTY, PartyBlocks.WORTH),
            Is.EqualTo(BytesOf(PartyBlocks.Worth(USED, NUMBERS))));

        [Test]
        public void AnotherNameIsWrittenOverTheBytesThatWereThere()
        {
            Story story = Read(PartyBlocks.Worth(USED, NUMBERS));
            story.Worth.Name = "Mast";
            story.Worth.QuestShares = 5f;
            byte[] stretch = (byte[])USED.Clone();
            Encoding.ASCII.GetBytes("Mast\0").CopyTo(stretch, 0);

            Assert.That(Of(Write(story), PARTY, PartyBlocks.WORTH),
                Is.EqualTo(BytesOf(PartyBlocks.Worth(stretch, 2.5f, 3f, 4500f, 0.75f, 60f, 5f, 8.5f, 9.5f))));
        }

        [Test]
        public void AStoryThatBeganHereHasNothingBehindItsName()
        {
            UnpackedSave written = Write(story =>
            {
                LevelWorth worth = story.Worth;
                (worth.Name, worth.Master, worth.Levels, worth.Experience) = ("Lower Deck", 2.5f, 3f, 4500f);
                (worth.BattlesPart, worth.MonsterShares, worth.QuestShares) = (0.75f, 60f, 70f);
                (worth.PerMonsterShare, worth.PerQuestShare) = (8.5f, 9.5f);
            });

            Assert.That(Of(written, PARTY, PartyBlocks.WORTH), Is.EqualTo(BytesOf(PartyBlocks.Worth("Lower Deck", NUMBERS))));
        }

        [Test]
        public void AnEmptyNameIsNone()
        {
            Story story = Read(PartyBlocks.Worth(string.Empty, NUMBERS));

            Assert.That((story.Worth.Name, story.Worth.Master), Is.EqualTo(((string)null, 2.5f)));
        }
    }
}
