using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>What is seen of the picture of a cutout: spec.md, 3.</summary>
    public sealed class CutoutPictureTests
    {
        private DrawnScreen screen;

        [TearDown]
        public void End() => screen?.Dispose();

        // ---- Which part, and which way round

        [Test]
        public void ItStandsUprightAsItsRowsAre()
        {
            screen = new DrawnScreen();
            screen.Add(DrawnScreen.Draw("rg", "bw"), 100, 100, 120, 120);
            screen.Draw();
            screen.AssertAt(102, 102, 'r');
            screen.AssertAt(117, 102, 'g');
            screen.AssertAt(102, 117, 'b');
            screen.AssertAt(117, 117, 'w');
        }

        [Test]
        public void APartOfItFillsTheCutout()
        {
            screen = new DrawnScreen();
            screen.Add(DrawnScreen.Draw("rrrr", "rgbr", "rrrr"), 100, 100, 120, 120, (1, 1, 3, 2));
            screen.Draw();
            screen.AssertAt(100, 100, 'g');
            screen.AssertAt(109, 119, 'g');
            screen.AssertAt(110, 100, 'b');
            screen.AssertAt(119, 119, 'b');
        }

        [Test]
        public void APartThatEndsBeforeItBeginsIsMirrored()
        {
            screen = new DrawnScreen();
            Picture picture = DrawnScreen.Draw("rg", "bw");
            screen.Add(picture, 0, 0, 20, 20, (2, 0, 0, 2));
            screen.Add(picture, 20, 0, 40, 20, (0, 2, 2, 0));
            screen.Draw();
            screen.AssertAt(2, 2, 'g');
            screen.AssertAt(17, 17, 'b');
            screen.AssertAt(22, 2, 'b');
            screen.AssertAt(37, 17, 'g');
        }

        [Test]
        public void ItIsMultipliedByTheColour()
        {
            screen = new DrawnScreen();
            Picture grey = MadeUpPictures.Plain(new Color32(200, 100, 50, 128));
            screen.Add(0, 0, 100, 100, DrawnScreen.WHITE);
            screen.Add(grey, 0, 0, 100, 100, new Vector4(0.5f, 1, 0, 0.5f));
            screen.Draw();
            const double ALPHA = 128 / 255.0 * 0.5;
            screen.AssertAt(
                50, 50, 100 * ALPHA + 255 * (1 - ALPHA), 100 * ALPHA + 255 * (1 - ALPHA), 255 * (1 - ALPHA));
        }

        [Test]
        public void ThePixelsWithTheNumber255AreNotSeen()
        {
            screen = new DrawnScreen();
            byte[] pixels = Enumerable.Repeat((byte)255, 4 * Picture.PIXEL_SIZE).ToArray();
            screen.Add(new Picture(2, 2, pixels, false, new byte[] { 0, 255, 254, 255 }), 0, 0, 20, 20);
            screen.Draw();
            screen.AssertAt(5, 5, 'w');
            screen.AssertAt(15, 5, 'x');
            screen.AssertAt(5, 15, 'w');
            screen.AssertAt(15, 15, 'x');
        }

        // ---- Squares, smooth, and fine

        [TestCase(640, 480, 1)]
        [TestCase(1280, 960, 2)]
        [TestCase(1300, 960, 2)]
        [TestCase(1281, 960, 2)]
        public void AtAWholeScaleEachPixelIsASquare(int width, int height, int scale)
        {
            screen = new DrawnScreen(width, height);
            screen.Add(DrawnScreen.Draw("rg"), 100, 100, 108, 104);
            screen.Draw();
            int left = (width - 640 * scale) / 2 + 100 * scale;
            for (int across = 0; across < 8 * scale; across++)
            {
                screen.AssertAt(left + across, 101 * scale, across < 4 * scale ? 'r' : 'g');
            }
        }

        [Test]
        public void AtAnyOtherScaleItIsSmooth()
        {
            // Two pixels, each 60 wide on the picture: from 30 to 90 the one goes over into the other.
            screen = new DrawnScreen(960, 720);
            screen.Add(DrawnScreen.Draw("rg"), 0, 0, 80, 40);
            screen.Draw();
            screen.AssertAt(10, 30, 'r');
            AssertMixed(45, 0.258);
            AssertMixed(60, 0.508);
            AssertMixed(75, 0.758);
            screen.AssertAt(110, 30, 'g');
        }

        [Test]
        public void ItGoesByTheScaleAndNotByTheSizeOfTheCutout()
        {
            // At a whole scale even one that is squeezed is in squares.
            screen = new DrawnScreen();
            screen.Add(DrawnScreen.Draw("rg"), 0, 0, 5, 40);
            screen.Draw();
            screen.AssertAt(1, 20, 'r');
            screen.AssertAt(3, 20, 'g');
            Assert.That(screen.At(2, 20).r % 255, Is.Zero);
        }

        [Test]
        public void ItBecomesSmoothAsThePictureIsGivenAnotherSize()
        {
            screen = new DrawnScreen();
            screen.Add(DrawnScreen.Draw("rg"), 0, 0, 80, 40);
            screen.Draw();
            screen.AssertAt(38, 20, 'r');
            using var other = new DrawnScreen(960, 720);
            RenderTexture before = screen.Level.Camera.targetTexture;
            screen.Level.Camera.targetTexture = other.Level.Camera.targetTexture;
            screen.Draw();
            Color32 middle = Read(other.Level.Camera.targetTexture, 57, 30);
            screen.Level.Camera.targetTexture = before;
            Assert.That((int)middle.r, Is.InRange(100, 160));
            Assert.That((int)middle.g, Is.InRange(100, 160));
        }

        [TestCase(640, 480)]
        [TestCase(960, 720)]
        [TestCase(1000, 750)]
        public void WhatIsFineIsSharpAndMixesOnePixelAtMost(int width, int height)
        {
            // The two pixels meet at 41 on the game's screen: between two pixels, at 61.5, and at 64.06.
            screen = new DrawnScreen(width, height);
            InterfaceViewUnderTest.SetFine(screen.View, true);
            screen.Add(DrawnScreen.Draw("rg"), 1, 0, 81, 40);
            screen.Draw();
            double border = 41 * width / 640.0;
            int row = height / 40;
            for (int across = (int)border - 10; across < (int)border + 10; across++)
            {
                double share = Math.Clamp(across + 1 - border, 0, 1);
                screen.AssertAt(across, row, 255 * (1 - share), 255 * share, 0, 4);
            }
        }

        // ---- What a letter must not take from its neighbours

        [TestCase(false)]
        [TestCase(true)]
        public void NothingFromBesideThePartIsSeen(bool isFine)
        {
            screen = new DrawnScreen(960, 720);
            InterfaceViewUnderTest.SetFine(screen.View, isFine);
            screen.Add(DrawnScreen.Draw("gggg", "grrg", "grrg", "gggg"), 100, 100, 121, 121, (1, 1, 3, 3));
            screen.Draw();
            Assert.That(screen.Level.Count(color => color.g > 0), Is.Zero);
            screen.AssertAt(151, 151, 'r');
            screen.AssertAt(180, 180, 'r');
        }

        [Test]
        public void APartOfLessThanAPixelShowsThatPixel()
        {
            screen = new DrawnScreen(960, 720);
            screen.Add(DrawnScreen.Draw("rgb"), 0, 0, 40, 40, (1.25f, 0, 1.5f, 1));
            screen.Draw();
            screen.AssertAt(1, 30, 'g');
            screen.AssertAt(30, 30, 'g');
            screen.AssertAt(58, 30, 'g');
        }

        [Test]
        public void TheEdgeOfALetterKeepsItsColour()
        {
            // Beside the white one is one that is not seen and would be green.
            screen = new DrawnScreen(960, 720);
            screen.Add(DrawnScreen.Draw("w."), 0, 0, 80, 40);
            screen.Draw();
            for (int across = 0; across < 120; across += 7)
            {
                double alpha = Math.Clamp(1 - (across + 0.5 - 30) / 60, 0, 1);
                screen.AssertAt(across, 30, 255 * alpha, 255 * alpha, 255 * alpha, 4);
            }
        }

        [Test]
        public void WhatIsNotSeenCountsWithTheMeanOfItsNeighbours()
        {
            // White, nothing, and black, each 60 wide on the picture. Nothing counts as grey, half as bright as white.
            screen = new DrawnScreen(960, 720);
            screen.Add(0, 0, 640, 480, new Vector4(0, 0, 1, 1));
            screen.Add(DrawnScreen.Draw("w.x"), 0, 0, 120, 40);
            screen.Draw();
            AssertOverBlue(45, 0.742, 0.871);
            AssertOverBlue(60, 0.492, 0.746);
            AssertOverBlue(90, 0.008, 0.5);
            AssertOverBlue(120, 0.508, 0.246);
        }

        // Each pixel is 60 wide, and the place is where that on the left goes over into the one in the middle.
        [TestCase(0.619, ".x.", "w.x", ".x.")]
        [TestCase(0.127, ".w.", "x.x", ".x.")]
        [TestCase(0.127, ".x.", "x.w", ".x.")]
        [TestCase(0.127, ".x.", "x.x", ".w.")]
        [TestCase(1.0, "...", "w..", "...")]
        [TestCase(0.746, ".x.", "w..", "...")]
        public void OfItsFourNeighboursThoseThatAreSeenCount(
            double color, string above, string between, string below)
        {
            screen = new DrawnScreen(960, 720);
            screen.Add(0, 0, 640, 480, new Vector4(0, 0, 1, 1));
            screen.Add(DrawnScreen.Draw(above, between, below), 0, 0, 120, 120);
            screen.Draw();
            AssertOverBlue(60, 0.492, color, 90);
        }

        // ---- One that moves

        [Test]
        public void OneThatMovesShowsItsPixelsAsTheyAreNow()
        {
            screen = new DrawnScreen();
            var moving = new Blinking(false);
            var played = new PlayedPicture(moving.Picture, new Dice(1));
            screen.Add(moving.Picture, 0, 0, 20, 20, (0, 0, 2, 1), played);
            screen.Draw();
            screen.AssertAt(5, 10, 'r');
            screen.AssertAt(15, 10, 'g');
            played.Advance(1);
            screen.Draw();
            screen.AssertAt(5, 10, 'g');
            screen.AssertAt(15, 10, 'r');
            played.GoTo(0);
            screen.Draw();
            screen.AssertAt(5, 10, 'r');
        }

        [Test]
        public void TwoThatPlayTheSamePictureMoveEachForItself()
        {
            screen = new DrawnScreen();
            var moving = new Blinking(false);
            var first = new PlayedPicture(moving.Picture, new Dice(1));
            var second = new PlayedPicture(moving.Picture, new Dice(1));
            screen.Add(moving.Picture, 0, 0, 20, 20, (0, 0, 2, 1), first);
            screen.Add(moving.Picture, 20, 0, 40, 20, (0, 0, 2, 1), second);
            second.Advance(1);
            screen.Draw();
            screen.AssertAt(5, 10, 'r');
            screen.AssertAt(25, 10, 'g');
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OneThatMovesIsFineAsTheOthersAre(bool isSmooth)
        {
            screen = new DrawnScreen(960, 720);
            InterfaceViewUnderTest.SetFine(screen.View, true);
            var moving = new Blinking(isSmooth);
            screen.Add(
                moving.Picture, 1, 0, 81, 40, (0, 0, 2, 1), new PlayedPicture(moving.Picture, new Dice(1)));
            screen.Draw();
            screen.AssertAt(60, 20, 'r');
            screen.AssertAt(61, 20, 127.5, 127.5, 0, 4);
            screen.AssertAt(62, 20, 'g');
        }

        [TestCase(false, 640, 480)]
        [TestCase(false, 960, 720)]
        [TestCase(true, 640, 480)]
        [TestCase(true, 960, 720)]
        public void WhetherItIsSmoothItSaysItself(bool isSmooth, int width, int height)
        {
            screen = new DrawnScreen(width, height);
            var moving = new Blinking(isSmooth);
            screen.Add(
                moving.Picture, 0, 0, 80, 40, (0, 0, 2, 1), new PlayedPicture(moving.Picture, new Dice(1)));
            screen.Draw();
            Color32 color = screen.At(30 * width / 640, 20);
            if (isSmooth)
            {
                DrawnLevel.AssertColor(color, 191, 64, 0, 4);
            }
            else
            {
                DrawnLevel.AssertColor(color, 255, 0, 0);
            }
        }

        // At a place of the game's screen from 30 to 90 at the scale 1.5, as in AtAnyOtherScaleItIsSmooth.
        private void AssertMixed(int across, double green) =>
            screen.AssertAt(across, 30, 255 * (1 - green), 255 * green, 0, 4);

        // White as much as the colour says, over blue as much as the alpha leaves of it.
        private void AssertOverBlue(int across, double alpha, double color, int down = 30) => screen.AssertAt(
            across, down, 255 * alpha * color, 255 * alpha * color, 255 * (alpha * color + 1 - alpha), 4);

        private static Color32 Read(RenderTexture from, int across, int down)
        {
            var copy = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false, true);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = from;
            copy.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0, false);
            RenderTexture.active = before;
            Color32 color = copy.GetPixels32()[(from.height - 1 - down) * from.width + across];
            UnityEngine.Object.DestroyImmediate(copy);
            return color;
        }

        /// <summary>Red and green side by side, which change places whenever it moves on.</summary>
        private sealed class Blinking : IMovement, IMovingPicture
        {
            private readonly bool isTurned;

            public Blinking(bool isSmooth, bool isTurned = false)
            {
                IsSmooth = isSmooth;
                this.isTurned = isTurned;
                Pixels = (byte[])DrawnScreen.Draw(isTurned ? "gr" : "rg").Pixels.Clone();
                Picture = new Picture(2, 1, (byte[])Pixels.Clone(), true, null, this);
            }

            public Picture Picture { get; }

            public bool IsSmooth { get; }

            public bool IsRepeated => false;

            public long Size => 1;

            public byte[] Pixels { get; }

            public IMovingPicture Start(Dice dice) => new Blinking(IsSmooth, isTurned);

            public bool Advance(float seconds)
            {
                for (int at = 0; at < Picture.PIXEL_SIZE; at++)
                {
                    (Pixels[at], Pixels[at + Picture.PIXEL_SIZE]) = (Pixels[at + Picture.PIXEL_SIZE], Pixels[at]);
                }

                return true;
            }

            public bool GoTo(int frame)
            {
                DrawnScreen.Draw("rg").Pixels.CopyTo(Pixels, 0);
                return true;
            }
        }
    }
}
