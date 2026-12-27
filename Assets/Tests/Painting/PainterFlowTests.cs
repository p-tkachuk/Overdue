using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// A text that is broken into lines. Letters are 5 wide and 9 high here: each goes 6 on, and a line 10 down.
    /// </summary>
    public sealed class PainterFlowTests
    {
        private PictureShelf shelf;
        private IFont font;

        [SetUp]
        public void SetUp()
        {
            shelf = new PictureShelf();
            shelf.AddFont("some", 5, 9);
            font = PaintingUnderTest.Painter(shelf, new Dice(1)).Font("some");
        }

        [Test]
        public void AWordThatDoesNotFitGoesToTheNextLine()
        {
            // "one two" is 18 and 7 and 18 wide.
            Assert.That(
                Flow("one two three", new TextRoom(10, 60, 10, 20)),
                Is.EqualTo(new[] { "10,20 onetwo", "10,30 three" }));
            Assert.That(Below("one two three", new TextRoom(10, 60, 10, 20)), Is.EqualTo(40));
        }

        [Test]
        public void ASpaceInAFlowGoesSevenOn()
        {
            var painted = new Painted(shelf);
            font.Flow(painted.Cutouts, "a b", new TextRoom(0, 100, 0, 0), Vector4.One);

            Assert.That(painted.Lefts, Is.EqualTo(new[] { 0f, 13f }));
        }

        [TestCase(43, "10,0 onetwo")]
        [TestCase(44, "10,0 onetwo")]
        public void AWordHasToEndBeforeTheRightEdge(int width, string row)
        {
            // The two words take 43, so that they fit only when the edge lies beyond that.
            string[] rows = Flow("one two", new TextRoom(10, 10 + width, 10, 0));

            Assert.That(rows, width > 43 ? Is.EqualTo(new[] { row }) : Is.EqualTo(new[] { "10,0 one", "10,10 two" }));
        }

        [Test]
        public void TheFirstLineBeginsWhereItIsTold()
        {
            Assert.That(Flow("one two", new TextRoom(10, 80, 40, 0)), Is.EqualTo(new[] { "40,0 one", "10,10 two" }));
        }

        [Test]
        public void AFirstWordThatDoesNotFitThereBeginsTheNextLine()
        {
            Assert.That(Flow("three", new TextRoom(10, 60, 40, 0)), Is.EqualTo(new[] { "10,10 three" }));
        }

        [Test]
        public void ALineBreakBeginsALine()
        {
            Assert.That(Flow("a\n\nb", new TextRoom(10, 60, 30, 0)), Is.EqualTo(new[] { "30,0 a", "10,20 b" }));
            Assert.That(Below("a\n\nb", new TextRoom(10, 60, 30, 0)), Is.EqualTo(30));
        }

        [Test]
        public void ATabPartsWordsAndTakesNoRoom()
        {
            Assert.That(Flow("one\ttwo", new TextRoom(10, 80, 10, 0)), Is.EqualTo(new[] { "10,0 onetwo" }));
            Assert.That(Flow("one\ttwo", new TextRoom(10, 40, 10, 0)), Is.EqualTo(new[] { "10,0 one", "10,10 two" }));
            var painted = new Painted(shelf);
            font.Flow(painted.Cutouts, "a\tb", new TextRoom(0, 100, 0, 0), Vector4.One);
            Assert.That(painted.Lefts, Is.EqualTo(new[] { 0f, 6f }));
        }

        [TestCase("one", 10)]
        [TestCase("one\n", 10)]
        [TestCase("one\n\n", 20)]
        [TestCase("one ", 0)]
        [TestCase("one\t", 0)]
        [TestCase("", 0)]
        public void WhatFollowsStandsBelowTheLastLineUnlessItEndsInASpace(string text, int below)
        {
            Assert.That(Below(text, new TextRoom(0, 100, 0, 0)), Is.EqualTo(below));
        }

        [Test]
        public void SpacesGoOnWithTheNextLine()
        {
            // "one" ends at 18 and the first space at 25, which is the edge: the second one is in the next line.
            Assert.That(Flow("one  a", new TextRoom(0, 25, 0, 0)), Is.EqualTo(new[] { "0,0 one", "7,10 a" }));
        }

        [TestCase(25, 20)]
        [TestCase(26, 10)]
        public void ASpaceAtTheEdgeBeforeALineBreakLeavesAnEmptyLine(int right, int top)
        {
            Assert.That(Flow("one \na", new TextRoom(0, right, 0, 0)), Is.EqualTo(new[] { "0,0 one", $"0,{top} a" }));
        }

        // Four letters end at 23 without the gap behind the last one, and at 24 with it.
        [TestCase(25)]
        [TestCase(24)]
        public void AWordWiderThanALineIsBrokenWhereItIsFull(int right)
        {
            Assert.That(
                Flow("abcdefghij", new TextRoom(0, right, 0, 0)),
                Is.EqualTo(new[] { "0,0 abcd", "0,10 efgh", "0,20 ij" }));
            Assert.That(Below("abcdefghij", new TextRoom(0, right, 0, 0)), Is.EqualTo(30));
        }

        [Test]
        public void AWordWiderThanALineBeginsWhereTheOneBeforeEnded()
        {
            Assert.That(Flow("a bcdefg", new TextRoom(0, 30, 0, 0)), Is.EqualTo(new[] { "0,0 abc", "0,10 defg" }));
        }

        [Test]
        public void ABrokenWordOfWhichNothingIsLeftEndsLikeAnyWord()
        {
            // All four letters end before the edge, and only the gap behind the last one does not.
            Assert.That(Flow("abcd e", new TextRoom(0, 24, 0, 0)), Is.EqualTo(new[] { "0,0 abcd", "0,10 e" }));
            Assert.That(Flow("abcd\ne", new TextRoom(0, 24, 0, 0)), Is.EqualTo(new[] { "0,0 abcd", "0,10 e" }));
        }

        [Test]
        public void ABrokenWordWithoutRoomForALetterBeginsTheNextLine()
        {
            // "one" and the space end at 25, and a letter there at 30, which is the edge.
            Assert.That(
                Flow("one abcdef", new TextRoom(0, 30, 0, 0)), Is.EqualTo(new[] { "0,0 one", "0,10 abcde", "0,20 f" }));
        }

        [Test]
        public void ALineTakesOneLetterAtLeast()
        {
            Assert.That(Flow("ab", new TextRoom(0, 2, 0, 0)), Is.EqualTo(new[] { "0,0 a", "0,10 b" }));
        }

        [Test]
        public void NoLineStandsLowerThanTheLast()
        {
            var room = new TextRoom(0, 100, 0, 0, 20);

            Assert.That(Flow("a\nb\nc\nd\ne", room), Is.EqualTo(new[] { "0,0 a", "0,10 b", "0,20 c" }));
            Assert.That(Below("a\nb\nc\nd\ne", room), Is.EqualTo(30));
        }

        [Test]
        public void ATextThatBeginsTooLowIsNotWritten()
        {
            Assert.That(Flow("a", new TextRoom(0, 100, 0, 21, 20)), Is.Empty);
            Assert.That(Below("a", new TextRoom(0, 100, 0, 21, 20)), Is.EqualTo(21));
        }

        [TestCase(0, "")]
        [TestCase(2, "0,0 on")]
        [TestCase(4, "0,0 one")]
        [TestCase(5, "0,0 one|0,10 t")]
        [TestCase(7, "0,0 one|0,10 two")]
        public void OnlySoManyLettersAreSeenAndTheOthersKeepTheirRoom(int shown, string rows)
        {
            var painted = new Painted(shelf);
            int below = font.Flow(painted.Cutouts, "one two", new TextRoom(0, 40, 0, 0), Vector4.One, shown);

            Assert.That(string.Join("|", painted.Rows), Is.EqualTo(rows));
            Assert.That(below, Is.EqualTo(20));
        }

        private string[] Flow(string text, in TextRoom room)
        {
            var painted = new Painted(shelf);
            font.Flow(painted.Cutouts, text, room, Vector4.One);
            return painted.Rows;
        }

        private int Below(string text, in TextRoom room) => font.Flow(null, text, room, Vector4.One);
    }
}
