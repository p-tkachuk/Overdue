using NUnit.Framework;
using Overdue.Pictures;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>How letters are drawn that are traced finer than the game has them.</summary>
    public sealed class TracedPictureTests
    {
        private DrawnScreen screen;

        [TearDown]
        public void End() => screen?.Dispose();

        [TestCase(false)]
        [TestCase(true)]
        public void OfATracedPictureEachPixelShowsTheMeanOfWhatLiesUnderIt(bool isFine)
        {
            // Four of its pixels lie under one of the screen: red, green, green and blue ones, and then white ones.
            screen = new DrawnScreen();
            InterfaceViewUnderTest.SetFine(screen.View, isFine);
            screen.Add(Traced("rggbwwww", "rggbwwww", "rggbwwww", "rggbwwww"), 100, 100, 102, 101);
            screen.Draw();
            screen.AssertAt(100, 100, 63.75, 127.5, 63.75, 3);
            screen.AssertAt(101, 100, 'w');
            screen.AssertAt(102, 100, 'x');
        }

        [Test]
        public void WhatIsNotSeenOfATracedPictureHasNoPartInTheColour()
        {
            // Half of it is not seen, and would be green.
            screen = new DrawnScreen();
            screen.Add(0, 0, 640, 480, new Vector4(0, 0, 1, 1));
            screen.Add(Traced("rr..", "rr..", "rr..", "rr.."), 100, 100, 101, 101);
            screen.Draw();
            screen.AssertAt(100, 100, 127.5, 0, 127.5, 3);
        }

        [Test]
        public void NothingFromBesideThePartOfATracedPictureIsSeen()
        {
            screen = new DrawnScreen(1000, 750);
            screen.Add(Traced("ggggggg", "grrrrrg", "grrrrrg", "ggggggg"), 100, 100, 103, 101, (1, 1, 6, 3));
            screen.Draw();
            Assert.That(screen.Level.Count(color => color.g > 0), Is.Zero);
            Assert.That(screen.Level.Count(color => color.r > 0), Is.GreaterThan(0));
        }

        [Test]
        public void SeenLargerATracedPictureIsSmooth()
        {
            screen = new DrawnScreen(960, 720);
            InterfaceViewUnderTest.SetFine(screen.View, true);
            screen.Add(Traced("rg"), 0, 0, 80, 40);
            screen.Draw();
            screen.AssertAt(10, 30, 'r');
            screen.AssertAt(45, 30, 255 * 0.742, 255 * 0.258, 0, 4);
            screen.AssertAt(60, 30, 255 * 0.492, 255 * 0.508, 0, 4);
            screen.AssertAt(75, 30, 255 * 0.242, 255 * 0.758, 0, 4);
            screen.AssertAt(110, 30, 'g');
        }

        private static Picture Traced(params string[] rows)
        {
            Picture drawn = DrawnScreen.Draw(rows);
            return new Picture(drawn.Width, drawn.Height, drawn.Pixels, true, isTraced: true);
        }
    }
}
