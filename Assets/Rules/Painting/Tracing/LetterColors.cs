using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;

namespace Overdue.Painting
{
    /// <summary>
    /// The colours of one letter, from the lowest to the uppermost. In most fonts a brighter one lies over all that are
    /// darker: the letter over its rim, and both over the shadow. In a font of dark letters it is the other way round.
    /// So a letter is a pile of shapes of one colour each, and each shape is made of the pixels of its colour and of all
    /// that lie over it.
    /// </summary>
    internal sealed class LetterColors
    {
        // How much red, green and blue add to how bright a colour is seen, of 100.
        private const int RED = 30, GREEN = 59, BLUE = 11;

        // Two pixels that touch by a corner alone belong together when their colours differ by no more than this, of
        // 255: those of a letter that goes from bright to dull do, a letter and its shadow do not.
        private const int ALIKE = 96;

        private const int MOST = 255;

        // What has this number in the palette is not there.
        private const byte NOTHING = 255;

        // To the right, down, to the left and up.
        private static readonly IReadOnlyList<(int X, int Y)> WAYS = new[] { (1, 0), (0, 1), (-1, 0), (0, -1) };

        private const int NONE = -1;
        private const int GREEN_SHIFT = 8, RED_SHIFT = 16;

        private readonly int side;

        // Which of the colours each pixel has; NONE for none.
        private readonly int[] layers;

        // Red, green and blue of each pixel in one number, while they are put in order.
        private readonly int[] packed;

        private readonly List<int> colors = new List<int>();
        private readonly Comparison<int> upwards;

        /// <param name="side">How many pixels the cell of a letter is wide and high.</param>
        /// <param name="areDark">As <see cref="AreDark"/> says of the font.</param>
        public LetterColors(int side, bool areDark)
        {
            this.side = side;
            layers = new int[side * side];
            packed = new int[side * side];
            int brighter = areDark ? -1 : 1;
            upwards = (one, other) => BrightnessOf(one) != BrightnessOf(other)
                ? (BrightnessOf(one) - BrightnessOf(other)) * brighter : one - other;
        }

        /// <summary>
        /// Whether the letters of a font are darker than what is around them, as black ones with a pale rim are. They are
        /// when on every side the pixels at the edge are brighter than those behind them. A shadow is on two sides only.
        /// </summary>
        public static bool AreDark(Picture sheet)
        {
            for (int way = 0; way < WAYS.Count; way++)
            {
                if (BrighterWithin(sheet, WAYS[way].X, WAYS[way].Y) >= 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>How many there are; 0 for a cell with nothing in it.</summary>
        public int Count => colors.Count;

        /// <param name="left">Where the cell of the letter begins in the sheet.</param>
        public void Read(Picture sheet, int left, int top)
        {
            colors.Clear();
            for (int at = 0; at < layers.Length; at++)
            {
                int pixel = (top + at / side) * sheet.Width + left + at % side;
                if (sheet.Numbers[pixel] == NOTHING)
                {
                    packed[at] = NONE;
                    continue;
                }

                int color = pixel * Picture.PIXEL_SIZE;
                packed[at] = (sheet.Pixels[color] << RED_SHIFT) | (sheet.Pixels[color + 1] << GREEN_SHIFT)
                    | sheet.Pixels[color + 2];
                if (!colors.Contains(packed[at]))
                {
                    colors.Add(packed[at]);
                }
            }

            colors.Sort(upwards);
            for (int at = 0; at < layers.Length; at++)
            {
                layers[at] = packed[at] == NONE ? NONE : colors.IndexOf(packed[at]);
            }
        }

        /// <summary>Red, green and blue of one of them, each from 0 to 255.</summary>
        /// <param name="layer">Which, counted from the lowest.</param>
        public Vector3 this[int layer] => new Vector3(RedOf(colors[layer]), GreenOf(colors[layer]), BlueOf(colors[layer]));

        /// <summary>Says which pixels have this colour or one that lies over it, row by row.</summary>
        public void FindShape(int layer, bool[] isInk)
        {
            for (int at = 0; at < layers.Length; at++)
            {
                isInk[at] = layers[at] >= layer;
            }
        }

        /// <summary>
        /// Whether two pixels of a shape that touch by a corner alone are one stroke. They are not when they are of
        /// colours far apart and the two pixels beside them are more alike: then those belong together, as the gap
        /// between a slant and its shadow does.
        /// </summary>
        /// <param name="x">Where the four pixels meet, counted in pixels from the left of the cell.</param>
        public bool IsJoined(int layer, int x, int y)
        {
            int above = (y - 1) * side + x, below = y * side + x;
            bool isFalling = layers[above - 1] >= layer;
            (int one, int other) = isFalling ? (above - 1, below) : (above, below - 1);
            (int beside, int across) = isFalling ? (above, below - 1) : (above - 1, below);
            int apart = Apart(one, other);
            return apart <= ALIKE || apart <= Apart(beside, across);
        }

        // How much brighter the pixels behind those at the edge are than these, all together, where the ground lies in
        // one direction.
        private static long BrighterWithin(Picture sheet, int x, int y)
        {
            long brighter = 0;
            for (int at = 0; at < sheet.Numbers.Length; at++)
            {
                (int column, int row) = (at % sheet.Width, at / sheet.Width);
                if (IsSeen(sheet, column, row) && !IsSeen(sheet, column + x, row + y)
                    && IsSeen(sheet, column - x, row - y))
                {
                    brighter += BrightnessAt(sheet, at - y * sheet.Width - x) - BrightnessAt(sheet, at);
                }
            }

            return brighter;
        }

        private static bool IsSeen(Picture sheet, int x, int y) =>
            x >= 0 && y >= 0 && x < sheet.Width && y < sheet.Height && sheet.Numbers[y * sheet.Width + x] != NOTHING;

        private static int BrightnessAt(Picture sheet, int pixel)
        {
            int color = pixel * Picture.PIXEL_SIZE;
            return sheet.Pixels[color] * RED + sheet.Pixels[color + 1] * GREEN + sheet.Pixels[color + 2] * BLUE;
        }

        // How far the colours of two pixels are from each other. Nothing is as far as can be from any colour.
        private int Apart(int one, int other)
        {
            if (packed[one] == NONE || packed[other] == NONE)
            {
                return packed[one] == packed[other] ? 0 : MOST;
            }

            return Math.Max(
                Math.Abs(RedOf(packed[one]) - RedOf(packed[other])),
                Math.Max(
                    Math.Abs(GreenOf(packed[one]) - GreenOf(packed[other])),
                    Math.Abs(BlueOf(packed[one]) - BlueOf(packed[other]))));
        }

        private static int BrightnessOf(int color) => RedOf(color) * RED + GreenOf(color) * GREEN + BlueOf(color) * BLUE;

        private static int RedOf(int color) => color >> RED_SHIFT;

        private static int GreenOf(int color) => (color >> GREEN_SHIFT) & MOST;

        private static int BlueOf(int color) => color & MOST;
    }
}
