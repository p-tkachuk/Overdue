using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>
    /// One frame after another: whatever has changed, the picture is as if nothing had been there before. spec.md, 5.
    /// </summary>
    public sealed class InterfaceChangeTests
    {
        private const int WIDTH = 400;
        private const int HEIGHT = 240;

        private static readonly Vector4 PALE = new Vector4(0.9f, 0.8f, 0.7f, 0.9f);

        // No two pixels are alike.
        private static readonly Picture MANY_COLOURS = MadeUpPictures.Of(
            4, 4, (across, down) => new Color32((byte)(40 + across * 60), (byte)(40 + down * 60), 120, 255));

        private DrawnScreen screen;

        [SetUp]
        public void Begin() => screen = new DrawnScreen(WIDTH, HEIGHT);

        [TearDown]
        public void End() => screen.Dispose();

        [TestCase("place of the first")]
        [TestCase("place of the second")]
        [TestCase("place of the third")]
        [TestCase("place of the fourth")]
        [TestCase("colour of the first")]
        [TestCase("colour of the second")]
        [TestCase("colour of the third")]
        [TestCase("colour of the fourth")]
        [TestCase("beginning of the part")]
        [TestCase("end of the part")]
        [TestCase("being free")]
        [TestCase("picture")]
        [TestCase("no picture")]
        public void WhateverChangesInACutoutIsSeenAtOnce(string what)
        {
            Cutout before = Letter(2);
            Cutout behind = Letter(9);
            Color32[] first = Follow(before, Make(null), behind);
            Color32[] second = Follow(before, Make(what), behind);
            Assert.That(CountDifferent(first, second), Is.GreaterThan(100), "The change can be seen.");
            Follow(before, Make(null), behind);
        }

        [Test]
        public void ItIsSeenAtOnceThatAnotherOnePlaysIt()
        {
            Picture picture = new MadeUpPictures.Brightening().Still();
            var first = new PlayedPicture(picture, new Dice(1));
            var second = new PlayedPicture(new MadeUpPictures.Brightening().Still(), new Dice(1));
            second.Advance(1);
            Cutout Played(PlayedPicture by) => new Cutout(
                picture, new Vector2(0, 0), new Vector2(300, 300), Vector2.Zero, new Vector2(8, 8), Vector4.One, by);
            Color32[] before = Follow(Played(first));
            Assert.That(CountDifferent(before, Follow(Played(second))), Is.GreaterThan(100), "It can be seen.");
        }

        [Test]
        public void SomeGoAndOthersComeBehindThoseThatStay()
        {
            Follow(Letters(0, 40));
            Follow(Letters(0, 10));
            Follow(Letters(0, 10).Concat(Letters(60, 30)).ToArray());
            Follow(Letters(0, 5).Append(Make(null)).Concat(Letters(20, 30)).ToArray());
            Follow(Letters(3, 30));
            Follow();
            Follow(Letters(0, 10));
        }

        [Test]
        public void ThoseThatStayAreThereWhenManyMoreCome()
        {
            Follow(Letters(0, 10));
            Follow(Letters(0, 700));
            Follow(Letters(0, 1200));
            Follow(Letters(0, 20));
        }

        // Shows a frame after those before, and sees to it that it is as on a screen where nothing has been.
        private Color32[] Follow(params Cutout[] cutouts)
        {
            Color32[] seen = Draw(screen, cutouts);
            using var untouched = new DrawnScreen(WIDTH, HEIGHT);
            Assert.That(CountDifferent(seen, Draw(untouched, cutouts)), Is.Zero, "Pixels that are other ones.");
            return seen;
        }

        private static Color32[] Draw(DrawnScreen on, IEnumerable<Cutout> cutouts)
        {
            on.Cutouts.Clear();
            on.Cutouts.AddRange(cutouts);
            on.Draw();
            return Enumerable.Range(0, WIDTH * HEIGHT).Select(at => on.At(at % WIDTH, at / WIDTH)).ToArray();
        }

        private static int CountDifferent(Color32[] one, Color32[] other) => one.Where((color, at) =>
            color.r != other[at].r || color.g != other[at].g || color.b != other[at].b).Count();

        // A shape that reaches beyond the rim of the game's screen, with one thing about it that is another.
        private static Cutout Make(string what)
        {
            CutoutCorner Corner(string name, float left, float top) => new CutoutCorner(
                new Vector2(left, top + (what == "place of the " + name ? 40 : 0)),
                what == "colour of the " + name ? DrawnScreen.GREEN : PALE);
            Picture picture = what == "picture" ? DrawnScreen.Draw("rg", "wb") : MANY_COLOURS;
            var partFrom = new Vector2(what == "beginning of the part" ? 1 : 0, 0);
            var partTo = new Vector2(what == "end of the part" ? 1 : 2, 2);
            return new Cutout(
                what == "no picture" ? null : picture, Corner("first", -50, 100), Corner("second", 300, 100),
                Corner("third", 300, 300), Corner("fourth", -50, 300), partFrom, partTo, what == "being free");
        }

        private static Cutout[] Letters(int first, int count) =>
            Enumerable.Range(first, count).Select(Letter).ToArray();

        // Each has a place of its own, and all show parts of one picture.
        private static Cutout Letter(int number)
        {
            var place = new Vector2(number % 40 * 16, number / 40 * 16);
            var part = new Vector2(number % 4, number / 4 % 4);
            return new Cutout(MANY_COLOURS, place, place + new Vector2(14, 14), part, part + Vector2.One, Vector4.One);
        }
    }
}
