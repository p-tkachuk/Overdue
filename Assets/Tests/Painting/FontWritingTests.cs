using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Texts that are cut, and texts in the middle of a box. A letter of the font is 5 wide and goes 6 on, a space goes
    /// 8 on, and a line is 9 high.
    /// </summary>
    public sealed class FontWritingTests
    {
        private BoardStage stage;
        private IFont font;

        [SetUp]
        public void SetUp()
        {
            stage = new BoardStage();
            font = stage.Painter.Font(BoardStage.FONT);
        }

        [TestCase("abc", 18, "abc")]
        [TestCase("abc", 17, "ab")]
        [TestCase("abc", 6, "a")]
        [TestCase("abc", 5, "")]
        [TestCase("abc", 0, "")]
        [TestCase("abc", -4, "")]
        [TestCase("", 50, "")]
        public void ALetterHasToEndBeforeTheWidth(string text, int width, string written)
        {
            var painted = new Painted(stage.Shelf);
            Assert.That(font.Cut(painted.Cutouts, text, 10, 20, width, Vector4.One), Is.EqualTo(written.Length));
            Assert.That(font.Cut(null, text, 10, 20, width, Vector4.One), Is.EqualTo(written.Length));
            Assert.That(painted.Rows, Is.EqualTo(written.Length == 0 ? new string[0] : new[] { $"10,20 {written}" }));
            Assert.That(painted.Lefts, Is.EqualTo(written.Select((_, at) => 10f + 6f * at)));
        }

        [Test]
        public void NothingComesBehindTheFirstThatDoesNotFit()
        {
            stage.Shelf.AddFont("mixed", letter => letter == 'm' ? (12, 9) : letter > ' ' ? (2, 9) : (0, 0));
            IFont mixed = stage.Painter.Font("mixed");
            Assert.That(mixed.Cut(null, "imi", 0, 0, 14, Vector4.One), Is.EqualTo(1));
            Assert.That(mixed.Cut(null, "imi", 0, 0, 16, Vector4.One), Is.EqualTo(2));
        }

        [Test]
        public void ACutTextHasItsColor()
        {
            var painted = new Painted(stage.Shelf);
            font.Cut(painted.Cutouts, "a", 0, 0, 50, new Vector4(0.2f, 0.4f, 0.6f, 0.8f));
            Assert.That(Painted.ColorOf(painted.Cutouts[0].First), Is.EqualTo("51 102 153 204"));
        }

        // "aa bb" is 32 wide.
        [TestCase("aa bb", 33, "84,45 aabb")]
        [TestCase("aa bb", 32, "94,41 aa/94,50 bb")]
        [TestCase("aa bb cc", 33, "84,41 aabb/94,50 cc")]
        [TestCase("a", 90, "97,45 a")]
        [TestCase("", 90, "")]
        public void ATextStandsInTheMiddle(string text, int width, string rows)
        {
            // The middle is at 100, 50.
            Assert.That(Middle(text, 100 - width / 2, 50 - 10, width, 20), Is.EqualTo(rows));
        }

        [TestCase(20, "44")]
        [TestCase(21, "44")]
        [TestCase(22, "45")]
        public void HalvesAreWhole(int height, string top)
        {
            // Two lines are 18 high, and three letters go 18.
            Assert.That(Middle("abc abc", 0, 43, 25, height), Is.EqualTo($"3,{top} abc/3,{int.Parse(top) + 9} abc"));
        }

        [Test]
        public void ATooWideWordIsBroken()
        {
            string rows = Middle("a bcdefghijklm", 0, 0, 30, 90);
            Assert.That(string.Concat(rows.Split('/').Select(row => row.Split(' ')[1])), Is.EqualTo("abcdefghijklm"));
            Assert.That(rows.Split('/').Length, Is.InRange(4, 6));
        }

        private string Middle(string text, int x, int y, int width, int height)
        {
            var painted = new Painted(stage.Shelf);
            font.Middle(painted.Cutouts, text, x, y, width, height, Vector4.One);
            return string.Join("/", painted.Rows);
        }
    }
}
