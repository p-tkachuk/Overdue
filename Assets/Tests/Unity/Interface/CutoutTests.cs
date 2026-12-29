using System;
using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>Where a cutout is and what colours it has: spec.md, 1 and 2.</summary>
    public sealed class CutoutTests
    {
        private DrawnScreen screen;

        [TearDown]
        public void End() => screen?.Dispose();

        // ---- The game's screen

        [Test]
        public void ItCoversItsPlacesToThePixel()
        {
            screen = new DrawnScreen();
            screen.Add(100, 50, 200, 150, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(100, 50, 200, 150);
        }

        [Test]
        public void TheScreenGrowsWithThePicture()
        {
            screen = new DrawnScreen(1280, 960);
            screen.Add(100, 50, 200, 150, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(200, 100, 400, 300);
        }

        [Test]
        public void ItLiesInTheMiddleOfAWidePicture()
        {
            // A half of the size, with 40 pixels on either side.
            screen = new DrawnScreen(400, 240);
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(40, 0, 360, 240);
        }

        [Test]
        public void ItLiesInTheMiddleOfAHighPicture()
        {
            screen = new DrawnScreen(320, 300);
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(0, 30, 320, 270);
        }

        [TestCase(643, 480, 1, 0)]
        [TestCase(640, 487, 0, 3)]
        public void AnOddRestIsRoundedDown(int width, int height, int left, int top)
        {
            screen = new DrawnScreen(width, height);
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(left, top, left + 640, top + 480);
        }

        [TestCase(5f)]
        [TestCase(150f)]
        public void HowMuchTheEyeSeesDoesNotMatter(float fieldOfView)
        {
            screen = new DrawnScreen(400, 240);
            screen.Shown.Eye = new Eye(new Vector3(300, 40, -9), new Vector3(30, 70, 0), fieldOfView);
            screen.Add(0, 0, 640, 480, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(40, 0, 360, 240);
        }

        [Test]
        public void WhatReachesBeyondTheScreenIsCutOff()
        {
            screen = new DrawnScreen(400, 240);
            screen.Add(-100, -100, 100, 100, DrawnScreen.RED);
            screen.Draw();
            AssertCovers(40, 0, 90, 50);
        }

        [Test]
        public void WhatIsFreeIsNot()
        {
            screen = new DrawnScreen(400, 240);
            AddFree(-60, 100, 700, 200);
            screen.Draw();
            AssertCovers(10, 50, 390, 100);
        }

        [Test]
        public void FreeOnesAndOthersGoTogether()
        {
            screen = new DrawnScreen(400, 240);
            AddFree(-60, 0, 700, 100);
            screen.Add(-60, 100, 700, 200, DrawnScreen.RED);
            AddFree(-60, 200, 700, 300);
            screen.Draw();
            screen.AssertAt(20, 25, 'r');
            screen.AssertAt(20, 75, 'x');
            screen.AssertAt(200, 75, 'r');
            screen.AssertAt(20, 125, 'r');
            screen.AssertAt(380, 125, 'r');
        }

        // ---- The sides of the window

        // The game's screen is half as large there, with 40 pixels on either side, or 30 above and below.
        [TestCase(400, 240, WindowSides.None, 340, 40, 350, 50)]
        [TestCase(400, 240, WindowSides.Right, 380, 40, 390, 50)]
        [TestCase(400, 240, WindowSides.All, 375, 40, 387, 50)]
        [TestCase(320, 300, WindowSides.Right, 300, 70, 310, 80)]
        [TestCase(320, 300, WindowSides.All, 300, 50, 310, 62)]
        public void ItGoesToItsSides(int width, int height, WindowSides sides, int left, int top, int right, int bottom)
        {
            screen = new DrawnScreen(width, height);
            InterfaceViewUnderTest.SetGoesToSides(screen.View, true);
            Add(600, 80, 620, 100, sides);
            screen.Draw();
            AssertCovers(left, top, right, bottom);
        }

        [TestCase(WindowSides.Right)]
        [TestCase(WindowSides.All)]
        public void ItStaysOnTheScreenWhenNobodyHasChosenOtherwise(WindowSides sides)
        {
            screen = new DrawnScreen(400, 240);
            Add(600, 80, 620, 100, sides);
            screen.Draw();
            AssertCovers(340, 40, 350, 50);
        }

        [TestCase(400, 240)]
        [TestCase(320, 300)]
        public void WhatIsAsLargeAsTheScreenFillsTheWindow(int width, int height)
        {
            screen = new DrawnScreen(width, height);
            InterfaceViewUnderTest.SetGoesToSides(screen.View, true);
            Add(0, 0, 640, 480, WindowSides.All);
            screen.Draw();
            Assert.That(screen.Level.Count(IsRed), Is.EqualTo(width * height));
        }

        [Test]
        public void WhatHasGoneToASideIsCutOffWhereTheScreenWouldEnd()
        {
            screen = new DrawnScreen(400, 240);
            InterfaceViewUnderTest.SetGoesToSides(screen.View, true);
            Add(-60, 0, 700, 100, WindowSides.Right);
            screen.Draw();
            AssertCovers(80, 0, 400, 50);
        }

        // ---- Shapes and colours

        [Test]
        public void TheColourGoesEvenlyFromCornerToCorner()
        {
            screen = new DrawnScreen();
            Vector4 dark = new Vector4(0, 0, 0, 1);
            AddShape(
                new CutoutCorner(new Vector2(0, 0), dark), new CutoutCorner(new Vector2(200, 0), DrawnScreen.RED),
                new CutoutCorner(new Vector2(200, 100), DrawnScreen.RED), new CutoutCorner(new Vector2(0, 100), dark));
            screen.Draw();
            foreach (int across in new[] { 10, 100, 190 })
            {
                foreach (int down in new[] { 5, 95 })
                {
                    screen.AssertAt(across, down, (across + 0.5) / 200 * 255, 0, 0);
                }
            }
        }

        [Test]
        public void TheFourCornersKeepTheirOrder()
        {
            screen = new DrawnScreen();
            AddShape(
                new CutoutCorner(new Vector2(0, 0), DrawnScreen.RED),
                new CutoutCorner(new Vector2(200, 0), DrawnScreen.GREEN),
                new CutoutCorner(new Vector2(200, 200), new Vector4(0, 0, 1, 1)),
                new CutoutCorner(new Vector2(0, 200), DrawnScreen.WHITE));
            screen.Draw();
            screen.AssertAt(1, 1, 253, 3, 3, 4);
            screen.AssertAt(198, 1, 1, 253, 3, 4);
            screen.AssertAt(198, 198, 1, 1, 253, 4);
            screen.AssertAt(1, 198, 253, 253, 253, 4);
        }

        [Test]
        public void ItIsHalvedFromTheFirstCornerToTheThird()
        {
            // Along that line the colour goes from the one to the other, whatever the other two have.
            screen = new DrawnScreen();
            AddShape(
                new CutoutCorner(new Vector2(0, 0), DrawnScreen.RED),
                new CutoutCorner(new Vector2(200, 0), DrawnScreen.GREEN),
                new CutoutCorner(new Vector2(200, 200), DrawnScreen.RED),
                new CutoutCorner(new Vector2(0, 200), DrawnScreen.GREEN));
            screen.Draw();
            screen.AssertAt(100, 100, 254, 1, 0, 4);
            screen.AssertAt(150, 50, 127, 127, 0, 4);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ABandLiesAslantWhicheverWayRoundItGoes(bool isTurned)
        {
            screen = new DrawnScreen();
            var corners = new List<Vector2>
            {
                new Vector2(100, 100), new Vector2(300, 200), new Vector2(300, 240), new Vector2(100, 140),
            };
            if (isTurned)
            {
                corners.Reverse();
            }

            AddShape(Red(corners[0]), Red(corners[1]), Red(corners[2]), Red(corners[3]));
            screen.Draw();
            screen.AssertAt(110, 125, 'r');
            screen.AssertAt(200, 170, 'r');
            screen.AssertAt(290, 215, 'r');
            screen.AssertAt(110, 200, 'x');
            screen.AssertAt(290, 140, 'x');
        }

        [Test]
        public void ItIsMixedWithWhatIsThere()
        {
            screen = new DrawnScreen();
            screen.Add(0, 0, 100, 100, new Vector4(0, 0.4f, 1, 1));
            screen.Add(0, 0, 100, 100, new Vector4(1, 0, 0, 0.25f));
            screen.Draw();
            screen.AssertAt(50, 50, 0.25 * 255, 0.75 * 0.4 * 255, 0.75 * 255);
        }

        [Test]
        public void ColoursAndAlphasAreLimited()
        {
            screen = new DrawnScreen();
            screen.Add(0, 0, 100, 100, new Vector4(0, 0, 1, 1));
            screen.Add(0, 0, 100, 100, new Vector4(2, -1, 0, 1.8f));
            screen.Add(100, 0, 200, 100, new Vector4(1, 1, 1, -1));
            screen.Add(200, 0, 300, 100, new Vector4(3, 0, 0, 0.5f));
            screen.Draw();
            screen.AssertAt(50, 50, 'r');
            screen.AssertAt(150, 50, 'x');
            screen.AssertAt(250, 50, 127.5, 0, 0);
        }

        [Test]
        public void NothingIsSeenOfWhatHasNoSize()
        {
            screen = new DrawnScreen();
            screen.Add(100, 100, 100, 200, DrawnScreen.RED);
            screen.Add(200, 100, 300, 100, DrawnScreen.RED);
            screen.Draw();
            Assert.That(screen.Level.Count(IsRed), Is.Zero);
        }

        [Test]
        public void EachCornerIsLimitedBeforeTheyAreMixed()
        {
            screen = new DrawnScreen();
            screen.Add(MadeUpPictures.Plain(new Color32(100, 100, 100, 255)), 0, 0, 100, 100, new Vector4(2, 2, 2, 2));
            var dark = new Vector4(0, 0, 0, 1);
            var bright = new Vector4(2, 2, 2, 1);
            AddShape(
                new CutoutCorner(new Vector2(100, 0), dark), new CutoutCorner(new Vector2(200, 0), bright),
                new CutoutCorner(new Vector2(200, 100), bright), new CutoutCorner(new Vector2(100, 100), dark));
            screen.Draw();
            screen.AssertAt(50, 50, 100, 100, 100);
            screen.AssertAt(150, 50, 128, 128, 128);
        }

        [TestCase(400, 240)]
        [TestCase(1600, 100)]
        [TestCase(100, 700)]
        public void OneCanCoverAllOfAnyWindow(int width, int height)
        {
            screen = new DrawnScreen(width, height);
            screen.Cutouts.Add(Cutout.OverAll(DrawnScreen.RED));
            screen.Draw();
            Assert.That(screen.Level.Count(IsRed), Is.EqualTo(width * height));
        }

        private void Add(float left, float top, float right, float bottom, WindowSides sides)
        {
            screen.Add(left, top, right, bottom, DrawnScreen.RED);
            Cutout.Send(screen.Cutouts, screen.Cutouts.Count - 1, sides);
        }

        private void AddFree(float left, float top, float right, float bottom) => screen.Cutouts.Add(new Cutout(
            null, Red(new Vector2(left, top)), Red(new Vector2(right, top)), Red(new Vector2(right, bottom)),
            Red(new Vector2(left, bottom)), Vector2.Zero, Vector2.Zero, isFree: true));

        private void AddShape(CutoutCorner first, CutoutCorner second, CutoutCorner third, CutoutCorner fourth) =>
            screen.Cutouts.Add(new Cutout(null, first, second, third, fourth, Vector2.Zero, Vector2.Zero));

        private static CutoutCorner Red(Vector2 place) => new CutoutCorner(place, DrawnScreen.RED);

        // Each pixel from the one corner to the other is red, and no other.
        private void AssertCovers(int left, int top, int right, int bottom)
        {
            foreach ((int across, int down) in new[]
            {
                (left, top), (right - 1, top), (right - 1, bottom - 1), (left, bottom - 1),
                ((left + right) / 2, (top + bottom) / 2),
            })
            {
                Assert.That(IsRed(screen.At(across, down)), Is.True, $"At {across}, {down}");
            }

            Assert.That(screen.Level.Count(IsRed), Is.EqualTo((right - left) * (bottom - top)));
        }

        private static bool IsRed(Color32 color) => color.r > 250 && color.g < 5 && color.b < 5;
    }
}
