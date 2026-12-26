using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The table of the corners in a level that comes from no save.</summary>
    internal sealed class EnteredCornerTests : EnteredTestBase
    {
        private const int ROW = 11;

        private static readonly int[] OF_NO_USE = new int[ROW];

        [Test]
        public void WithoutCornersTheTableIsEmpty() =>
            Assert.That(Written(new SavedMap().With("classname", "crate")).Find(WALKS, 0).Bytes,
                Is.EqualTo(new byte[] { 0, 0, 0, 0, 8, 0, 0, 0 }));

        [Test]
        public void ACornerLeadsToAllThatItsTargetNames()
        {
            SavedMap map = Corners(("a", "b;c"), ("c", "A"), ("b", "c"), ("B", "a"));

            Assert.That(RowsOf(map), Is.EqualTo(new[] { Row(2, 2, 3, 1), Row(3, 0), Row(4, 1), Row(5, 0) }));
        }

        [TestCase("target", "!kill")]
        [TestCase("target", "!KILL")]
        [TestCase("wait", "-1")]
        [TestCase("wait", "-1.0")]
        public void AnEndLeadsNowhere(string word, string value)
        {
            SavedMap map = new SavedMap().With(new Dictionary<string, string>
            {
                ["classname"] = "path_corner", ["targetname"] = "a", ["target"] = "a2", [word] = value,
            }.SelectMany(one => new[] { one.Key, one.Value }).ToArray()).With("classname", "path_corner", "targetname", "a2");

            Assert.That(RowsOf(map), Is.EqualTo(new[] { Row(2), Row(3) }));
        }

        [Test]
        public void ACornerWithoutANameOrWithATargetThatNobodyIsHasNoUse()
        {
            SavedMap map = new SavedMap().With("classname", "path_corner", "target", "b")
                .With("classname", "path_corner", "targetname", "b", "target", "nobody")
                .With("classname", "path_corner", "targetname", "c", "target", "gate").With("classname", "crate", "targetname", "Gate");

            Assert.That(RowsOf(map), Is.EqualTo(new[] { OF_NO_USE, OF_NO_USE, Row(4) }));
        }

        [Test]
        public void ACornerLeadsNotToItselfAndToNoneTwice() =>
            Assert.That(RowsOf(Corners(("a", "a;b;b"), ("b", "a;b;a"))), Is.EqualTo(new[] { Row(2, 1), Row(3, 0) }));

        [Test]
        public void ACornerLeadsToNoMoreThanEight()
        {
            SavedMap map = Corners(Enumerable.Range(0, 10).Select(index => (index == 0 ? "a" : "b", index == 0 ? "b" : "a")).ToArray());

            Assert.That(RowsOf(map)[0], Is.EqualTo(Row(2, 1, 2, 3, 4, 5, 6, 7, 8)));
        }

        [Test]
        public void ACornerThatHasGoneIsNotInTheTable() =>
            Assert.That(RowsOf(Corners(("a", "b"), ("b", "c"), ("c", "a")), level => level.Remove(level.Find(2))),
                Is.EqualTo(new[] { Row(3, 1), Row(4) }));

        [Test]
        public void ACornerStaysOfUseWhenWhatStoodThereHasGone()
        {
            SavedMap map = Corners(("a", "Statue"), ("b", "nothing")).With("classname", "crate", "targetname", "statue");

            Assert.That(RowsOf(map, level => level.Remove(level.Find(4))), Is.EqualTo(new[] { Row(2), OF_NO_USE }));
        }

        [Test]
        public void ACornerThatNamesOnlyItselfIsOfUseAndLeadsNowhere() =>
            Assert.That(RowsOf(Corners(("a", "A"), ("b", "a"))), Is.EqualTo(new[] { Row(2), Row(3, 0) }));

        [Test]
        public void WhoGoesToACornerHasItsRowInHisBlock()
        {
            SavedMap map = Corners(("a", "b"), ("b", "a")).With("classname", "character");

            UnpackedSave written = Written(map, level => level.Find(4).Walk = new WalkState { Corner = level.Find(3) });

            Assert.That((written.Walk(4).Whole(3 * 4), written.Walk(4).Whole(4 * 4)), Is.EqualTo((1, 1)));
        }

        private static SavedMap Corners(params (string Name, string Target)[] corners)
        {
            var map = new SavedMap();
            foreach ((string name, string target) in corners)
            {
                map.With("classname", "path_corner", "targetname", name, "target", target);
            }

            return map;
        }

        private static int[] Row(int number, params int[] leadsTo) => new[] { 1, number }
            .Concat(leadsTo).Concat(Enumerable.Repeat(-1, 8 - leadsTo.Length)).Append(leadsTo.Length).ToArray();

        private int[][] RowsOf(SavedMap map, Action<Level> change = null)
        {
            UnpackedSave.SavedNumbers table = Written(map, change).Find(WALKS, 0);
            Assert.That((table.Whole(4), table.Bytes.Length), Is.EqualTo((8, 8 + table.Whole(0) * ROW * 4)));
            return Enumerable.Range(0, table.Whole(0))
                .Select(row => Enumerable.Range(0, ROW).Select(column => table.Whole(8 + (row * ROW + column) * 4)).ToArray()).ToArray();
        }
    }
}
