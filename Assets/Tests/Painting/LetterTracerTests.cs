using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Pictures;

namespace Overdue.Tests
{
    /// <summary>
    /// The finer letters that are traced from the few pixels of a font: which stairs become slants, and that all else
    /// stays as the game has it.
    /// </summary>
    public sealed class LetterTracerTests
    {
        private const int SHEET = 256, CELL = 16, SCALE = 4, FINE_CELL = CELL * SCALE;
        private const byte NOTHING = 255;

        // The letters of the pictures below: the letter, its rim, its shadow, and another colour that is as bright as the
        // rim. All others are nothing.
        private const string KINDS = "#o.r";
        private static readonly byte[][] COLORS =
        {
            new byte[] { 200, 200, 200 }, new byte[] { 120, 120, 120 }, new byte[] { 0, 0, 0 },
            new byte[] { 240, 80, 0 },
        };

        private Picture traced;

        [Test]
        public void ThePictureIsFourTimesAsLargeAndSaysThatItIsTraced()
        {
            Trace('A', "##", "##");
            Assert.That((traced.Width, traced.Height, traced.IsTraced), Is.EqualTo((SHEET * SCALE, SHEET * SCALE, true)));
        }

        [TestCase(" ##", " ##", " ##")]
        [TestCase("####", "#  #", "#  #", "####")]
        [TestCase(" # ", "###", " # ", " # ", " # ")]
        [TestCase("#####", "#o...", "####.", "#o...", "#####")]
        [TestCase("####    ", "########", "########")]
        [TestCase("##", " #", " #", " #")]
        public void ALetterWithoutAStairIsTheGamesEnlarged(params string[] rows)
        {
            // Straight strokes, a hole, the bar of a "t", a rim and a shadow, a single step between long sides, and a
            // pixel beside the end of a stroke.
            Trace('A', rows);
            AssertEnlarged('A', rows, 0, 0, CELL, CELL);
        }

        [Test]
        public void PixelsThatTouchByTheirCornersBecomeOneSlant()
        {
            Trace('/', "    #", "   #", "  #", " #", "#");

            // Along its middle, also where two pixels meet, and beside it, where each has a corner.
            for (int down = 2 * SCALE; down <= 3 * SCALE; down++)
            {
                Assert.That(Alpha('/', 5 * SCALE - 1 - down, down), Is.EqualTo(255), $"In the middle, {down} down");
                Assert.That(Alpha('/', 5 * SCALE + 3 - down, down), Is.LessThan(100), $"On the right, {down} down");
                Assert.That(Alpha('/', 5 * SCALE - 5 - down, down), Is.LessThan(100), $"On the left, {down} down");
            }
        }

        [Test]
        public void SuchASlantIsAsThickAsAStraightStrokeOfOnePixel()
        {
            Trace('/', "    #", "   #", "  #", " #", "#");

            // Across, a slant at 45 degrees is the root of 2 times as wide as it is thick.
            for (int down = 2 * SCALE; down < 3 * SCALE; down++)
            {
                double across = Enumerable.Range(0, 5 * SCALE).Sum(x => Alpha('/', x, down)) / 255.0 / SCALE;
                Assert.That(across, Is.EqualTo(Math.Sqrt(2)).Within(0.03), $"{down} down");
            }
        }

        [Test]
        public void TheEndsOfASlantKeepTheirCorners()
        {
            Trace('/', "    #", "   #", "  #", " #", "#");
            Assert.That(Alpha('/', 5 * SCALE - 1, 0), Is.EqualTo(255), "The corner that points away");
            Assert.That(Alpha('/', 0, 5 * SCALE - 1), Is.EqualTo(255));
            Assert.That(Alpha('/', 4 * SCALE + 2, 0), Is.EqualTo(255), "The end itself");
            Assert.That(Alpha('/', 4 * SCALE, 0), Is.InRange(1, 254), "Only the corner beside the slant is cut.");
        }

        [Test]
        public void AStairOfLongerStepsBecomesOneSlant()
        {
            Trace('A', "##      ", "####    ", "######  ", "########", "########");

            // It goes two pixels to the right for each one down, from its first step to its last.
            for (int down = 0; down < 3 * SCALE - 1; down++)
            {
                double covered = Enumerable.Range(0, 8 * SCALE).Sum(x => Alpha('A', x, down)) / 255.0;
                double below = Enumerable.Range(0, 8 * SCALE).Sum(x => Alpha('A', x, down + 1)) / 255.0;
                Assert.That(below - covered, Is.EqualTo(2).Within(0.01), $"{down} down");
            }

            Assert.That(Alpha('A', 0, 0), Is.EqualTo(255), "The corners at its ends stay.");
            Assert.That(Alpha('A', 8 * SCALE - 1, 3 * SCALE), Is.EqualTo(255));
        }

        [Test]
        public void ACornerWithoutItsPixelIsCutStraight()
        {
            Trace('O', " ####", "#####", "#####", "#####");
            Assert.That(Alpha('O', SCALE, 0), Is.LessThan(128), "The step is cut off");
            Assert.That(Alpha('O', SCALE - 1, SCALE - 1), Is.EqualTo(255), "and filled up,");
            Assert.That(Alpha('O', 0, 0), Is.Zero, "but not all of it.");
            Assert.That(Alpha('O', 2 * SCALE, 0), Is.EqualTo(255), "No more than a third of a pixel is cut off.");
            Assert.That(Alpha('O', 0, 2 * SCALE), Is.EqualTo(255));
            AssertEnlarged('O', new[] { " ####", "#####", "#####", "#####" }, 2, 2, 4, 4);
        }

        [Test]
        public void APixelThatStandsOutOfAStrokeIsNoStair()
        {
            // The corner on the left is made round, with two pixels between it and the one that stands out.
            string[] rows = { "   #   ", " ##### ", "#######", "#######" };
            Trace('$', rows);
            AssertEnlarged('$', rows, 2, 0, 3, 2);
            Assert.That(Alpha('$', SCALE, SCALE), Is.LessThan(128), "The corner is cut all the same.");
        }

        [Test]
        public void TheShadowOfASlantIsASlantOfItsOwn()
        {
            // Each pixel of the letter has its shadow one to the right and one down. Between them is a hole.
            Trace('/', "   #", "  # .", " # .", "# .", " .");
            Assert.That(Color('/', 2 * SCALE + 2, SCALE + 2), Is.EqualTo(COLORS[0]));
            Assert.That(Color('/', 3 * SCALE + 2, 2 * SCALE + 2), Is.EqualTo(COLORS[2]));

            // The hole has the letter above and on its left, and the shadow below and on its right.
            for (int across = 0; across < SCALE; across++)
            {
                Assert.That(Alpha('/', 3 * SCALE + across, 2 * SCALE - 1 - across), Is.Zero, $"In the hole, {across}");
            }

            Assert.That(Alpha('/', 3 * SCALE - 1, 2 * SCALE), Is.LessThan(128), "The holes are one gap,");
            Assert.That(Alpha('/', 3 * SCALE, SCALE), Is.EqualTo(255), "the letter goes on beside it");
            Assert.That(Color('/', 3 * SCALE, SCALE), Is.EqualTo(COLORS[0]));
            Assert.That(Alpha('/', 4 * SCALE - 1, 2 * SCALE - 1), Is.EqualTo(255), "and so does the shadow.");
            Assert.That(Color('/', 4 * SCALE - 1, 2 * SCALE - 1), Is.EqualTo(COLORS[2]));
        }

        [Test]
        public void ALetterGoesOnInItsRimAcrossACorner()
        {
            Trace('A', "# ", " o");
            Assert.That(Alpha('A', SCALE, SCALE - 1), Is.GreaterThan(128));
            Assert.That(Alpha('A', SCALE - 1, SCALE), Is.GreaterThan(128));
        }

        [Test]
        public void ASlantHasTheColourOfItsLetterAlone()
        {
            // The shadow lies below all of it, and has the same slant on the left.
            Trace('A', "#   ", "##  ", "### ", "####", "....");
            for (int at = 0; at < 4 * SCALE * 4 * SCALE; at++)
            {
                (int x, int y) = (at % (4 * SCALE), at / (4 * SCALE));
                if (Alpha('A', x, y) > 0)
                {
                    Assert.That(Color('A', x, y), Is.EqualTo(COLORS[0]), $"At {x}, {y}");
                }
            }
        }

        [Test]
        public void WhereALetterEndsInASlantWhatLiesBelowIsSeenBesideIt()
        {
            Trace('A', "#...", "##..", "###.", "####");
            for (int at = 0; at < 4 * SCALE * 4 * SCALE; at++)
            {
                Assert.That(Alpha('A', at % (4 * SCALE), at / (4 * SCALE)), Is.EqualTo(255), $"At {at}");
            }

            // Half of this pixel is the letter's.
            Assert.That(Color('A', 2 * SCALE - 1, SCALE)[0], Is.InRange(50, 150));
            Assert.That(Color('A', 2 * SCALE + 1, SCALE), Is.EqualTo(COLORS[2]));
            Assert.That(Color('A', SCALE, SCALE + 2), Is.EqualTo(COLORS[0]));
        }

        [Test]
        public void InAFontOfBrightLettersTheBrightOnesAreJoined()
        {
            Trace('A', "....", ".#..", "..#.", "....");
            Assert.That(Color('A', 2 * SCALE, 2 * SCALE - 1), Is.EqualTo(COLORS[0]));
            Assert.That(Color('A', 2 * SCALE - 1, 2 * SCALE), Is.EqualTo(COLORS[0]));
        }

        [Test]
        public void InAFontOfDarkLettersWithAPaleRimTheDarkOnesAreJoined()
        {
            Trace('A', "oooo", "o.oo", "oo.o", "oooo");
            Assert.That(Color('A', 2 * SCALE, 2 * SCALE - 1), Is.EqualTo(COLORS[2]));
            Assert.That(Color('A', 2 * SCALE - 1, 2 * SCALE), Is.EqualTo(COLORS[2]));
        }

        [Test]
        public void AShadowOnTwoSidesDoesNotMakeLettersDark()
        {
            // The shadow is on the right and below, where the edge is darker than what is behind it.
            Trace('A', "##o ", "#o#.", "o##.", " ...");
            Assert.That(Color('A', SCALE, SCALE - 1), Is.EqualTo(COLORS[0]), "The rim is the letter's, and under it.");
        }

        [Test]
        public void NothingOfALetterComesIntoTheCellsBesideIt()
        {
            Trace('A', Enumerable.Repeat(new string('#', CELL), CELL).ToArray());
            int seen = Enumerable.Range(0, SHEET * SCALE * SHEET * SCALE)
                .Count(at => traced.Pixels[at * Picture.PIXEL_SIZE + 3] > 0);
            Assert.That(seen, Is.EqualTo(FINE_CELL * FINE_CELL));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void WhateverTheLettersLookLikeWhatIsFullStaysSoAndWhatIsEmptyToo(int seed)
        {
            var random = new Random(seed);
            bool[] isInk = Enumerable.Range(0, SHEET * SHEET).Select(_ => random.Next(100) < 55).ToArray();
            traced = PaintingUnderTest.Trace(Sheet(SHEET, (x, y) => isInk[y * SHEET + x] ? 0 : -1));
            for (int at = 0; at < isInk.Length; at++)
            {
                (int x, int y) = (at % SHEET, at / SHEET);
                if (x % CELL == 0 || y % CELL == 0 || x % CELL == CELL - 1 || y % CELL == CELL - 1)
                {
                    continue;
                }

                bool[] around = (from down in new[] { -1, 0, 1 } from across in new[] { -1, 0, 1 }
                    select isInk[(y + down) * SHEET + x + across]).ToArray();
                if (around.Distinct().Count() == 1)
                {
                    int alpha = AlphaAt(x * SCALE + SCALE / 2, y * SCALE + SCALE / 2);
                    Assert.That(alpha, Is.EqualTo(around[0] ? 255 : 0), $"At {x}, {y}");
                }
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void WhateverTheColoursTheMiddleOfASquareOfThemKeepsItsOwn(int seed)
        {
            // Squares of three pixels each way. No slant reaches the middle of one that lies in the cell of a letter.
            const int SQUARE = 3, SQUARES = SHEET / SQUARE + 1;
            var random = new Random(seed);
            int[] kinds = Enumerable.Range(0, SQUARES * SQUARES).Select(_ => random.Next(KINDS.Length + 1) - 1).ToArray();
            traced = PaintingUnderTest.Trace(Sheet(SHEET, (x, y) => kinds[y / SQUARE * SQUARES + x / SQUARE]));
            int count = 0;
            for (int at = 0; at < kinds.Length; at++)
            {
                (int left, int top) = (at % SQUARES * SQUARE, at / SQUARES * SQUARE);
                if (left / CELL != (left + SQUARE - 1) / CELL || top / CELL != (top + SQUARE - 1) / CELL
                    || left + SQUARE > SHEET || top + SQUARE > SHEET)
                {
                    continue;
                }

                (int x, int y) = ((left + 1) * SCALE + SCALE / 2, (top + 1) * SCALE + SCALE / 2);
                Assert.That(AlphaAt(x, y), Is.EqualTo(kinds[at] < 0 ? 0 : 255), $"At {left}, {top}");
                if (kinds[at] >= 0)
                {
                    byte[] color = traced.Pixels.Skip((y * traced.Width + x) * Picture.PIXEL_SIZE).Take(3).ToArray();
                    Assert.That(color, Is.EqualTo(COLORS[kinds[at]]), $"At {left}, {top}");
                }

                count++;
            }

            Assert.That(count, Is.GreaterThan(1000));
        }

        [Test]
        public void SmallerLettersAreTracedTheSameWay()
        {
            traced = PaintingUnderTest.Trace(Sheet(SHEET / 2, (x, y) => x < 3 && y < 5 ? 0 : -1));
            Assert.That((traced.Width, traced.IsTraced), Is.EqualTo((SHEET / 2 * SCALE, true)));
            Assert.That(traced.Pixels[(4 * traced.Width + 4) * Picture.PIXEL_SIZE + 3], Is.EqualTo(255));
        }

        [Test]
        public void WhatIsNoPictureOfLettersIsGivenBackAsItIs()
        {
            var withoutPalette = new Picture(SHEET, SHEET, new byte[SHEET * SHEET * Picture.PIXEL_SIZE], true);
            var notSquare = new Picture(
                32, 16, new byte[32 * 16 * Picture.PIXEL_SIZE], false, new byte[32 * 16]);
            Assert.That(PaintingUnderTest.Trace(withoutPalette), Is.SameAs(withoutPalette));
            Assert.That(PaintingUnderTest.Trace(notSquare), Is.SameAs(notSquare));
            Assert.That(PaintingUnderTest.Trace(null), Is.Null);
        }

        private void Trace(char letter, params string[] rows) => traced = PaintingUnderTest.Trace(Sheet(SHEET, (x, y) =>
        {
            (int across, int down) = (x - letter % CELL * CELL, y - letter / CELL * CELL);
            return down >= 0 && down < rows.Length && across >= 0 && across < rows[down].Length
                ? KINDS.IndexOf(rows[down][across]) : -1;
        }));

        // By the number of the colour of each pixel, less than 0 for nothing.
        private static Picture Sheet(int size, Func<int, int, int> colorAt)
        {
            var numbers = new byte[size * size];
            var pixels = new byte[numbers.Length * Picture.PIXEL_SIZE];
            for (int at = 0; at < numbers.Length; at++)
            {
                int color = colorAt(at % size, at / size);
                numbers[at] = color < 0 ? NOTHING : (byte)color;
                COLORS[Math.Max(0, color)].CopyTo(pixels, at * Picture.PIXEL_SIZE);
                pixels[at * Picture.PIXEL_SIZE + 3] = 255;
            }

            return new Picture(size, size, pixels, false, numbers);
        }

        // Whether a part of a letter is as the game has it: each pixel a square of its own colour.
        private void AssertEnlarged(char letter, string[] rows, int left, int top, int right, int bottom)
        {
            for (int y = top * SCALE; y < bottom * SCALE; y++)
            {
                for (int x = left * SCALE; x < right * SCALE; x++)
                {
                    (int across, int down) = (x / SCALE, y / SCALE);
                    int kind = down < rows.Length && across < rows[down].Length ? KINDS.IndexOf(rows[down][across]) : -1;
                    Assert.That(Alpha(letter, x, y), Is.EqualTo(kind < 0 ? 0 : 255), $"At {x}, {y}");
                    if (kind >= 0)
                    {
                        Assert.That(Color(letter, x, y), Is.EqualTo(COLORS[kind]), $"At {x}, {y}");
                    }
                }
            }
        }

        // In fine pixels from the corner of the letter's cell.
        private int Alpha(char letter, int x, int y) =>
            AlphaAt(letter % CELL * FINE_CELL + x, letter / CELL * FINE_CELL + y);

        private byte[] Color(char letter, int x, int y) => traced.Pixels
            .Skip(((letter / CELL * FINE_CELL + y) * traced.Width + letter % CELL * FINE_CELL + x) * Picture.PIXEL_SIZE)
            .Take(3).ToArray();

        private int AlphaAt(int x, int y) => traced.Pixels[(y * traced.Width + x) * Picture.PIXEL_SIZE + 3];
    }
}
