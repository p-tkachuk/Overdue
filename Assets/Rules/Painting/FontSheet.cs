using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>The picture of a font: a cell for each letter, and how far the letters reach in them.</summary>
    internal sealed class FontSheet
    {
        private const int SIZE = 256;
        private const int CELL = 16;
        private const int CELLS_IN_ROW = SIZE / CELL;
        private const int CELLS = CELLS_IN_ROW * CELLS_IN_ROW;

        // Where a pixel has its alpha, behind red, green and blue.
        private const int ALPHA = 3;

        // What has this number in the palette is not there.
        private const byte NOTHING = 255;

        // A font whose name begins so has a black shadow, which does not count.
        private const string SHADOWED = "_";

        private const int WIDTH_WITHOUT_INK = 7;
        private const int LEAST_HEIGHT = 4;

        private const char SPACE = ' ';
        private const char OTHER_SPACE = (char)160;
        private const char UNKNOWN = '?';

        private readonly Picture picture;
        private readonly LetterSheet shown;
        private readonly int[] widths = new int[CELLS];

        // The cells in which there is anything to be seen, be it a shadow.
        private readonly bool[] isSeen = new bool[CELLS];

        private FontSheet(Picture picture, LetterSheet shown, bool isShadowed)
        {
            this.picture = picture;
            this.shown = shown;
            Height = LEAST_HEIGHT;
            for (int cell = 0; cell < CELLS; cell++)
            {
                (int width, int height) = Measure(cell, isShadowed);
                widths[cell] = width == 0 || cell == SPACE || cell == OTHER_SPACE ? WIDTH_WITHOUT_INK : width;

                // The marks of choices and the like do not make a line higher.
                Height = cell > SPACE ? Math.Max(Height, height) : Height;
            }

            isSeen[SPACE] = false;
        }

        /// <summary>The height of all letters.</summary>
        public int Height { get; }

        /// <param name="shown">The same picture, as it is painted.</param>
        /// <returns>Null for a picture that is none of a font, and for null.</returns>
        public static FontSheet Read(Picture picture, LetterSheet shown, string name) =>
            picture != null && picture.Width == SIZE && picture.Height == SIZE
                ? new FontSheet(picture, shown, name.StartsWith(SHADOWED, StringComparison.Ordinal)) : null;

        public int WidthOf(char letter) => widths[CellOf(letter)];

        /// <param name="x">Where the letter is, by its upper left corner.</param>
        public void Paint(List<Cutout> to, char letter, int x, int y, Vector4 color)
        {
            int cell = CellOf(letter);
            if (isSeen[cell])
            {
                var part = new Vector2(cell % CELLS_IN_ROW * CELL, cell / CELLS_IN_ROW * CELL);
                shown.Paint(to, new Vector2(x, y), part, new Vector2(CELL, CELL), color);
            }
        }

        private static int CellOf(char letter) => letter < CELLS ? letter : UNKNOWN;

        // The last column and row that have ink, counted from 1; 0 without ink.
        private (int Width, int Height) Measure(int cell, bool isShadowed)
        {
            (int width, int height) = (0, 0);
            int first = cell / CELLS_IN_ROW * CELL * SIZE + cell % CELLS_IN_ROW * CELL;
            for (int y = 0; y < CELL; y++)
            {
                for (int x = 0; x < CELL; x++)
                {
                    int pixel = first + y * SIZE + x;
                    if (IsSeen(pixel))
                    {
                        isSeen[cell] = true;
                        if (!isShadowed || !IsBlack(pixel))
                        {
                            width = Math.Max(width, x + 1);
                            height = y + 1;
                        }
                    }
                }
            }

            return (width, height);
        }

        private bool IsSeen(int pixel) => picture.Numbers != null
            ? picture.Numbers[pixel] != NOTHING : picture.Pixels[pixel * Picture.PIXEL_SIZE + ALPHA] > 0;

        private bool IsBlack(int pixel)
        {
            int at = pixel * Picture.PIXEL_SIZE;
            return picture.Pixels[at] == 0 && picture.Pixels[at + 1] == 0 && picture.Pixels[at + 2] == 0;
        }
    }
}
