using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Who is in the party and who is not, and all that a save has of somebody.</summary>
    internal sealed class PartyMemberTests : SavedPartyTestBase
    {
        // Another number at each place, but for the three that stand there twice and the four that nobody knows.
        private static readonly byte[] FIGURES = PartyBlocks.Row(
            92, 11.5f, 12.5f, 13.5f, 11.5f, 12.5f, 13.5f, 16500, 17, 1800f, 1750.5f, 128f, 99.25f, 40f, 7.5f, 0, 0, 3, 5, 24, 0, 2, 4, 0);

        private static readonly byte[] ANNA = PartyBlocks.Row(
            "Anna", 2, "Oilskin", 1, "Knife", 1, FIGURES, 2, "Net Throw", "Whistle", 2, "swim", 2.5f, "knots", 1f, 10f, -20f, 30.5f);

        private static readonly byte[] BO = PartyBlocks.Member("Bo", 4f, 5f, 6f);

        [Test]
        public void EveryFigureIsRead()
        {
            Member anna = Anna();

            Assert.That((anna.Attributes.Might, anna.Attributes.Agility, anna.Attributes.Wisdom), Is.EqualTo((11.5f, 12.5f, 13.5f)));
            Assert.That((anna.Experience, anna.Level, anna.ToldLevel), Is.EqualTo((16500, 17, 17)));
            Assert.That((anna.MostHealth, anna.Health), Is.EqualTo((1800f, 1750.5f)));
            Assert.That((anna.MostNrg, anna.Nrg, anna.NrgAtOnce), Is.EqualTo((128f, 99.25f, 24)));
            Assert.That((anna.MostBouge, anna.Bouge), Is.EqualTo((40f, 7.5f)));
            Assert.That((anna.Shields, anna.MostShields), Is.EqualTo((3, 5)));
            Assert.That((anna.BodyBonus, anna.MindBonus), Is.EqualTo((2, 4)));
            Assert.That(anna.Unread, Is.Null);
        }

        [Test]
        public void GearSkillsAndPlaceAreRead()
        {
            Member anna = Anna();

            Assert.That(anna.Name, Is.EqualTo("Anna"));
            Assert.That(anna.Worn.Select(one => one.Name), Is.EqualTo(new[] { "Oilskin", "Knife" }));
            Assert.That(anna.Skills, Is.EqualTo(new[] { "Net Throw", "Whistle" }));
            Assert.That(anna.WorldSkills.Select(one => (one.Name, one.Level)), Is.EqualTo(new[] { ("swim", 2.5f), ("knots", 1f) }));
            Assert.That(anna.Place, Is.EqualTo(new Vector3(10f, -20f, 30.5f)));
        }

        [Test]
        public void EverythingAboutSomebodyWhoIsMadeHereIsWritten()
        {
            byte[] party = Only(Write(story => story.Party.Others.Add(MadeAnna())), PartyBlocks.MEMBERS);

            Assert.That(party, Is.EqualTo(PartyBlocks.PartyOf(new byte[0][], new[] { ANNA }, string.Empty).Item3));
        }

        [Test]
        public void NumbersThatNobodyKnowsComeOutAgain()
        {
            byte[] figures = PartyBlocks.Row(new byte[56], 1, 2, new byte[12], 3, new byte[8], 4);
            (uint, uint, byte[]) block = PartyBlocks.PartyOf(
                new byte[0][], new[] { PartyBlocks.Row("Anna", 0, 92, figures, 0, 0, 0f, 0f, 0f), BO }, string.Empty);

            Assert.That(Read(block).Party.Others.Select(one => one.Unread == null), Is.EqualTo(new[] { false, true }));
            Assert.That(Again(block), Is.EqualTo(block.Item3));
        }

        [Test]
        public void ThoseInThePartyAndTheOthersKeepTheirOrder()
        {
            (uint, uint, byte[]) block = PartyBlocks.PartyOf(
                new[] { PartyBlocks.Member("Dora"), ANNA }, new[] { BO, PartyBlocks.Member("Cleo") }, "Anna");

            Party party = Read(block).Party;

            Assert.That(party.Members.Select(one => one.Name), Is.EqualTo(new[] { "Dora", "Anna" }));
            Assert.That(party.Others.Select(one => one.Name), Is.EqualTo(new[] { "Bo", "Cleo" }));
            Assert.That(party.Leader, Is.SameAs(party.Members[1]));
        }

        [TestCase("Bo", "Bo")]
        [TestCase("bO", "Bo")]
        [TestCase("Cleo", "Anna", Description = "She is not in the party.")]
        [TestCase("", "Anna")]
        public void WhoLeadsIsOneOfThoseInTheParty(string name, string leads)
        {
            Party party = Read(PartyBlocks.PartyOf(new[] { ANNA, BO }, new[] { PartyBlocks.Member("Cleo") }, name)).Party;

            Assert.That(party.Leader, Is.SameAs(party.Find(leads)));
        }

        [Test]
        public void NobodyLeadsAPartyOfNobody()
        {
            (uint, uint, byte[]) block = PartyBlocks.PartyOf(new byte[0][], new[] { BO }, string.Empty);

            Assert.That(Read(block).Party.Leader, Is.Null);
            Assert.That(Again(block), Is.EqualTo(block.Item3));
        }

        [Test]
        public void TheLeaderIsWrittenByNameAndNotMovedInTheList()
        {
            byte[] party = Only(Write(story =>
            {
                story.Party.Money = 666000;
                story.Party.Members.Add(new Member("Bo") { Place = new Vector3(4f, 5f, 6f) });
                story.Party.Members.Add(new Member("Dora"));
                story.Party.Leader = story.Party.Members[1];
            }), PartyBlocks.MEMBERS);

            Assert.That(party, Is.EqualTo(PartyBlocks.Row(666000, 2, BO, PartyBlocks.Member("Dora"), 0, 0, "Dora", 0)));
        }

        [Test]
        public void MembersOfTwoStoriesAreNotTheSame()
        {
            Overdue.Saves.ISave save = Read(SaveOf(PartyBlocks.PartyOf(new[] { ANNA }, new byte[0][], "Anna")));
            Member first = save.Story().Party.Leader;
            first.Health = 1f;
            first.Worn.Clear();
            first.Skills.Clear();
            first.WorldSkills[0].Level = 9f;

            Member second = save.Story().Party.Leader;

            Assert.That((second.Health, second.Worn.Count, second.Skills.Count, second.WorldSkills[0].Level),
                Is.EqualTo((1750.5f, 2, 2, 2.5f)));
        }

        private static Member MadeAnna()
        {
            var anna = new Member("Anna")
            {
                Attributes = new Attributes(11.5f, 12.5f, 13.5f), Experience = 16500, Level = 17, ToldLevel = 16, MostHealth = 1800f,
                Health = 1750.5f, MostNrg = 128f, Nrg = 99.25f, MostBouge = 40f, Bouge = 7.5f, Shields = 3, MostShields = 5,
                NrgAtOnce = 24, BodyBonus = 2, MindBonus = 4, Place = new Vector3(10f, -20f, 30.5f),
            };
            anna.Worn.Add(new Thing("Oilskin"));
            anna.Worn.Add(new Thing("Knife"));
            anna.Skills.Add("Net Throw");
            anna.Skills.Add("Whistle");
            anna.WorldSkills.Add(new WorldSkill("swim", 2.5f));
            anna.WorldSkills.Add(new WorldSkill("knots", 1f));
            return anna;
        }

        private Member Anna() => Read(PartyBlocks.PartyOf(new[] { ANNA }, new byte[0][], "Anna")).Party.Members.Single();
    }
}
