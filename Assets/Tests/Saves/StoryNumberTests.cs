using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The numbers of the dialogs, and in which order they stand in a file.</summary>
    internal sealed class StoryNumberTests : StoryTestBase
    {
        // As a file has them: the two that begin with "quay" have the same number for the order.
        private static readonly (string, float)[] ROWS =
        {
            ("mill", 2f), ("bells", -7f), ("net", 1e6f), ("quay21", 1f), ("quay1p", 0.75f), ("tide", 3f),
        };

        [Test]
        public void NumbersAreReadWithTheirNames()
        {
            Variables read = Read(StoryBlocks.Numbers(("mill", 2f), ("Bell_rung", 0.1f), ("net", -300f))).Variables;

            Assert.That(read.Numbers, Is.EquivalentTo(new Dictionary<string, double>
            {
                ["mill"] = 2.0, ["Bell_rung"] = 0.1f, ["net"] = -300.0,
            }));
        }

        [Test]
        public void ANumberOfTheLevelIsThereWithZeroToo()
        {
            Variables read = Read(StoryBlocks.Numbers(("@crane", 0f), ("@buoy", 5f))).Variables;

            Assert.That(read.Numbers.Select(one => one.Key), Is.EquivalentTo(new[] { "@crane", "@buoy" }));
        }

        [Test]
        public void OfTwoNamesInOnePlaceTheLastOneInTheFileWasMadeFirst()
        {
            Variables read = Read(StoryBlocks.Numbers(ROWS)).Variables;

            Assert.That(read.Numbers.Select(one => one.Key).Where(one => one.StartsWith("quay")), Is.EqualTo(new[] { "quay1p", "quay21" }));
        }

        [Test]
        public void NumbersThatWereReadStandInTheirOrderAgain() =>
            Assert.That(Of(WriteAgain(StoryBlocks.Numbers(ROWS)), DIALOGS, 1), Is.EqualTo(BytesOf(StoryBlocks.Numbers(ROWS))));

        [Test]
        public void NumbersStandInAnOrderThatComesFromTheirNames()
        {
            UnpackedSave written = Write(story =>
            {
                foreach (string name in new[] { "net", "ab", "rope", "Bell_rung", "bells", "harbour", "mill", "b" })
                {
                    story.Variables.Set(name, 1);
                }
            });

            Assert.That(Names(written), Is.EqualTo(new[] { "b", "ab", "mill", "harbour", "rope", "bells", "Bell_rung", "net" }));
        }

        [Test]
        public void SmallAndCapitalLettersGiveTheSamePlace()
        {
            // One that differs from "quay21" in more than its case, and stands in one place with it.
            UnpackedSave written = Write(story =>
            {
                story.Variables.Set("QUAY1P", 1);
                story.Variables.Set("tide", 1);
                story.Variables.Set("quay21", 1);
                story.Variables.Set("net", 1);
            });

            Assert.That(Names(written), Is.EqualTo(new[] { "net", "quay21", "QUAY1P", "tide" }));
        }

        [Test]
        public void OfThoseInOnePlaceTheNewestComesFirst()
        {
            Story story = Read(StoryBlocks.Numbers(ROWS));
            story.Variables.Set("quay1p", 0);
            story.Variables.Set("quay1p", 4);
            story.Variables.Set("quay21", 5);

            Assert.That(Names(Write(story)), Is.EqualTo(new[] { "mill", "bells", "net", "quay1p", "quay21", "tide" }));
        }

        [Test]
        public void ANumberIsANameOf40BytesAndAFloat()
        {
            UnpackedSave written = Write(story =>
            {
                story.Variables.Set("mill", 1.0 / 3.0);
                story.Variables.Set("@crane", 0);
            });

            Assert.That(Of(written, DIALOGS, 1), Is.EqualTo(BytesOf(StoryBlocks.Numbers(("mill", (float)(1.0 / 3.0)), ("@crane", 0f)))));
        }

        [Test]
        public void OfALongNameThirtyNineLettersAreKept()
        {
            string name = "the_harbour_mill_and_all_that_lies_behind_it";

            byte[] row = Of(Write(story => story.Variables.Set(name, 1)), DIALOGS, 1).Single();

            Assert.That(row, Is.EqualTo(BytesOf(StoryBlocks.Numbers((name.Substring(0, 39), 1f))).Single()));
        }

        private static IEnumerable<string> Names(UnpackedSave written)
        {
            byte[] rows = Of(written, DIALOGS, 1).Single();
            return Enumerable.Range(0, rows.Length / 44).Select(row => UnpackedSave.SavedNumbers.TextIn(rows, row * 44, 40));
        }
    }
}
