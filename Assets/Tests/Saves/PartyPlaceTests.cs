using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Where the members of the party stand, in the block and in the level.</summary>
    internal sealed class PartyPlaceTests : SavedPartyTestBase
    {
        private static readonly Vector3 PLACE = new Vector3(7f, 8f, 9f);

        // Dora leads, although she joined last. Her record has no class, but nobody asks for that.
        private static Story Crew()
        {
            var story = new Story();
            foreach (string name in new[] { "Bo", "Cleo", "Dora" })
            {
                story.Party.Members.Add(new Member(name) { Place = PLACE });
            }

            story.Party.Others.Add(new Member("Anna") { Place = PLACE });
            story.Party.Leader = story.Party.Members[2];
            return story;
        }

        [Test]
        public void WhoIsInTheLevelIsWrittenWhereHeStandsThere()
        {
            Level level = LevelWith(new WrittenEntity(2, "crate").At(4f, 5f, 6f), new WrittenEntity(3, "crate").At(-4f, -5f, -6f));
            level.Companions[0] = level.Find(2);
            level.Companions[1] = level.Find(3);
            Story story = Crew();

            byte[] party = Only(Write(story, level), PartyBlocks.MEMBERS);

            Assert.That(party, Is.EqualTo(PartyBlocks.PartyOf(
                new[]
                {
                    PartyBlocks.Member("Bo", 4f, 5f, 6f), PartyBlocks.Member("Cleo", -4f, -5f, -6f),
                    PartyBlocks.Member("Dora", 1f, 2f, 3f),
                },
                new[] { PartyBlocks.Member("Anna", 7f, 8f, 9f) }, "Dora").Item3));
            Assert.That(story.Party.Everybody.Select(one => one.Place), Is.All.EqualTo(PLACE));
        }

        [Test]
        public void WhoIsNotInTheLevelIsWrittenWhereHisRecordSays()
        {
            Level level = LevelWith(new WrittenEntity(3, "crate").At(-4f, -5f, -6f));
            level.Companions[1] = level.Find(3);

            byte[] party = Only(Write(Crew(), level), PartyBlocks.MEMBERS);

            Assert.That(party, Is.EqualTo(PartyBlocks.PartyOf(
                new[]
                {
                    PartyBlocks.Member("Bo", 7f, 8f, 9f), PartyBlocks.Member("Cleo", -4f, -5f, -6f),
                    PartyBlocks.Member("Dora", 1f, 2f, 3f),
                },
                new[] { PartyBlocks.Member("Anna", 7f, 8f, 9f) }, "Dora").Item3));
        }

        [Test]
        public void TheOthersOfThePartyAreTheLevelsCompanions()
        {
            // Bo's class is that of 4 and 5, and Cleo's that of 3.
            Level level = LevelOfCrew(
                new WrittenEntity(3, "Character").At(7f, 8f, 9f), new WrittenEntity(4, "runner").At(4f, 5f, 6f),
                new WrittenEntity(5, "runner").At(7f, 8f, 9f));

            Assert.That(level.Companions, Is.EqualTo(new[] { level.Find(4), level.Find(3) }));
        }

        [Test]
        public void OneWhoStandsElsewhereOrIsNotThereIsNoCompanion()
        {
            // The first runner stands elsewhere, and there is no character at all.
            Level level = LevelOfCrew(new WrittenEntity(4, "runner").At(4f, 5f, 6.5f), new WrittenEntity(5, "runner").At(4f, 5f, 6f));

            Assert.That(level.Companions, Is.EqualTo(new Entity[] { null, null }));
        }

        [TestCase("Dora", TestName = "OneWithoutAClassIsNoCompanion")]
        [TestCase("Emil", TestName = "OneWithoutARecordIsNoCompanion")]
        public void OneOfNoClassIsNoCompanion(string name)
        {
            WrittenSave save = SaveOf(PartyBlocks.PartyOf(
                new[] { PartyBlocks.Member("Anna"), PartyBlocks.Member(name) }, new byte[0][], "Anna"));
            save.With(new WrittenEntity(2, string.Empty));

            Assert.That(Read(save).Level(MAP).Companions, Is.EqualTo(new Entity[] { null, null }));
        }

        [Test]
        public void WhoLeadsTheLevelIsNoCompanion()
        {
            WrittenSave save = SaveOf(PartyBlocks.PartyOf(
                new[] { PartyBlocks.Member("Anna", 1f, 2f, 3f), PartyBlocks.Member("Bo", 1f, 2f, 3f) }, new byte[0][], "Anna"));
            save.Leader.Text(1398, "runner").At(1f, 2f, 3f);

            Assert.That(Read(save).Level(MAP).Companions, Is.EqualTo(new Entity[] { null, null }));
        }

        // The save of a crew: Bo at 4 5 6 and Cleo at 7 8 9 follow Anna, and Dora, who is not in it, could be anywhere.
        private Level LevelOfCrew(params WrittenEntity[] entities)
        {
            WrittenSave save = SaveOf(PartyBlocks.PartyOf(
                new[]
                {
                    PartyBlocks.Member("Bo", 4f, 5f, 6f), PartyBlocks.Member("Anna", 1f, 2f, 3f),
                    PartyBlocks.Member("Cleo", 7f, 8f, 9f),
                },
                new[] { PartyBlocks.Member("Dora") }, "Anna")).With(entities);
            save.Leader.At(1f, 2f, 3f);
            return Read(save).Level(MAP);
        }
    }
}
