using System.Globalization;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What does not come back when its map is entered again.</summary>
    internal sealed class StoryGoneTests : StoryTestBase
    {
        private const string BY_PLACE = "8c5f77a \"!\" \"!\" 12 -340 5", BY_WORD = "ffffffff \"two crabs\" \"battlegroupname\" 0 0 0";

        [Test]
        public void WhatIsGoneFromAPlaceIsRead()
        {
            GoneThings gone = Read(StoryBlocks.Gone(BY_PLACE)).Gone.All.Single();

            Assert.That((gone.Map, gone.Place), Is.EqualTo((0x8c5f77au, new Vector3(12f, -340f, 5f))));
            Assert.That((gone.Key, gone.Value), Is.EqualTo(((string)null, (string)null)));
        }

        [Test]
        public void WhatIsGoneByAWordIsRead()
        {
            GoneThings gone = Read(StoryBlocks.Gone(BY_WORD)).Gone.All.Single();

            Assert.That((gone.Map, gone.Key, gone.Value), Is.EqualTo((0xffffffffu, "battlegroupname", "two crabs")));
            Assert.That(gone.Place, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void WhatWentLastStandsFirst()
        {
            (uint, uint, byte[])[] rows =
            {
                StoryBlocks.Gone("3 \"!\" \"!\" 3 3 3"), StoryBlocks.Gone(BY_WORD), StoryBlocks.Gone("1 \"!\" \"!\" 1 1 1"),
            };

            Story story = Read(rows);

            Assert.That(story.Gone.All.Select(one => one.Map), Is.EqualTo(new[] { 1u, 0xffffffffu, 3u }));
            Assert.That(Of(Write(story), GAME, 7), Is.EqualTo(BytesOf(rows)));
        }

        [Test]
        public void EachIsWrittenAsARowOfItsOwn()
        {
            UnpackedSave written = Write(story =>
            {
                story.Gone.All.Add(new GoneThings(0xffffffff, "battlegroupname", "two crabs"));
                story.Gone.All.Add(new GoneThings(0x8c5f77a, new Vector3(12f, -340f, 5f)));
                story.Gone.All.Add(new GoneThings(0, new Vector3(0f, 100000f, 0f)));
            });

            Assert.That(Of(written, GAME, 7), Is.EqualTo(BytesOf(
                StoryBlocks.Gone("0 \"!\" \"!\" 0 100000 0"), StoryBlocks.Gone(BY_PLACE), StoryBlocks.Gone(BY_WORD))));
        }

        [Test]
        public void WhatIsGoneIsWrittenTheSameOnAnyComputer()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                // Its minus is another letter.
                CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
                Assert.That(
                    Of(WriteAgain(StoryBlocks.Gone(BY_PLACE)), GAME, 7), Is.EqualTo(BytesOf(StoryBlocks.Gone(BY_PLACE))));
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Test]
        public void LettersOfAWordAreKept()
        {
            const string ROW = "1 \"caf\u00e9\" \"battlegroupname\" 0 0 0";
            Assert.That(Of(WriteAgain(StoryBlocks.Gone(ROW)), GAME, 7), Is.EqualTo(BytesOf(StoryBlocks.Gone(ROW))));
        }

        [Test]
        public void AnOddWordDoesNotSpoilTheSave()
        {
            UnpackedSave written = Write(story =>
            {
                story.Gone.All.Add(new GoneThings(1, "battlegroupname", "two \"big\" crabs"));
                story.Gone.All.Add(new GoneThings(2, new Vector3(1f, 2f, 3f)));
            });

            Story read = Read(Of(written, GAME, 7).Select(row => ((uint)GAME, 7u, row)).ToArray());
            Assert.That(read.Gone.All.Last().Place, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void APlaceIsRoundedToWholeUnits() =>
            Assert.That(Of(Write(story => story.Gone.All.Add(new GoneThings(1, new Vector3(12.75f, -7.75f, 3.25f)))), GAME, 7),
                Is.EqualTo(BytesOf(StoryBlocks.Gone("1 \"!\" \"!\" 13 -8 3"))));
    }
}
