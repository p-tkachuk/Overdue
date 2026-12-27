using NUnit.Framework;
using Overdue.Pictures;
using Overdue.Unity.Levels;

namespace Overdue.Tests
{
    /// <summary>The pictures that are taken of a level for a saved game.</summary>
    public sealed class PhotographTests
    {
        private const int SIDE = 32;

        // A colour of the wall and what a gamma of 2 makes of it.
        private const byte DARK = 64;

        [Test]
        public void ItHasTheWholeUsualScreenSqueezedIntoItsSize()
        {
            // A window that is wider than the usual one, as most are.
            using var level = new DrawnLevel(240, 120);
            level.Map.Add(DrawnLevel.Look(level.Paint("red", 200, 0, 0)), DrawnLevel.Wall(100, right: 0, bottom: 0));
            level.Map.Add(DrawnLevel.Look(level.Paint("green", 0, 200, 0)), DrawnLevel.Wall(100, left: 0, bottom: 0));
            level.Map.Add(DrawnLevel.Look(level.Paint("blue", 0, 0, 200)), DrawnLevel.Wall(100, top: 0));
            level.Draw();

            Picture taken = level.View.Photograph(SIDE, SIDE);

            Assert.That((taken.Width, taken.Height), Is.EqualTo((SIDE, SIDE)));
            AssertPixel(taken, 1, 1, 200, 0, 0);
            AssertPixel(taken, SIDE - 2, 1, 0, 200, 0);
            AssertPixel(taken, 1, SIDE - 2, 0, 0, 200);
        }

        [Test]
        public void TheBrightnessThatThePlayerHasChosenIsNotInIt()
        {
            using var level = new DrawnLevel();
            level.Map.Add(DrawnLevel.Look(level.Paint("dark", DARK, DARK, DARK)), DrawnLevel.Wall(100));
            level.Shown.Gamma = 2f;
            level.Draw();

            AssertPixel(level.View.Photograph(SIDE, SIDE), SIDE / 2, SIDE / 2, DARK, DARK, DARK);
        }

        [Test]
        public void WithoutALevelItIsBlack()
        {
            using var level = new DrawnLevel();

            AssertPixel(level.View.Photograph(SIDE, SIDE), 0, 0, 0, 0, 0);
        }

        private static void AssertPixel(Picture picture, int across, int down, int red, int green, int blue)
        {
            int at = ((down * picture.Width) + across) * Picture.PIXEL_SIZE;
            Assert.That(picture.Pixels[at], Is.EqualTo(red).Within(3), "red");
            Assert.That(picture.Pixels[at + 1], Is.EqualTo(green).Within(3), "green");
            Assert.That(picture.Pixels[at + 2], Is.EqualTo(blue).Within(3), "blue");
            Assert.That(picture.Pixels[at + 3], Is.EqualTo(byte.MaxValue), "alpha");
        }
    }
}
