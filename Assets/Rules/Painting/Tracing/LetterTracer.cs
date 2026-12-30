using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;

namespace Overdue.Painting
{
    /// <summary>
    /// Draws the letters of a font anew and finer. Every pixel keeps its colour and its place, and so do all straight
    /// sides and corners: only the stairs of slanted strokes are made straight (<see cref="LetterOutline"/>). Every
    /// letter keeps its cell and its size, so that a text takes the same room. It may be asked from any thread, and takes
    /// too long for a frame.
    /// </summary>
    public sealed class LetterTracer
    {
        /// <summary>How many fine pixels go into each one of the font.</summary>
        public const int SCALE = 4;

        /// <summary>How many letters are in a row of a font's picture, and how many rows it has.</summary>
        internal const int LETTERS_IN_ROW = 16;

        private const int ALPHA = 3;
        private const float MOST = 255f;

        private readonly Picture sheet;
        private readonly int cell;
        private readonly int fineCell;
        private readonly byte[] pixels;

        private readonly LetterColors colors;
        private readonly PixelBorder border;
        private readonly LetterOutline outline = new LetterOutline();
        private readonly Coverage coverage;
        private readonly Func<int, int, bool> isJoined;
        private readonly Action<IReadOnlyList<BorderCorner>> draw;
        private readonly Action<Vector2, Vector2> addLine;

        // The pixels of the shape that is drawn, and which of the colours it has.
        private readonly bool[] isInk;
        private int layer;

        // How much of each fine pixel the shape covers, how much all brighter ones do, and the colours that are seen
        // in it, each as often as it has of the pixel.
        private readonly float[] covered;
        private readonly float[] coveredAbove;
        private readonly Vector3[] sums;

        private LetterTracer(Picture sheet)
        {
            this.sheet = sheet;
            cell = sheet.Width / LETTERS_IN_ROW;
            fineCell = cell * SCALE;
            pixels = new byte[sheet.Pixels.Length * SCALE * SCALE];
            colors = new LetterColors(cell, LetterColors.AreDark(sheet));
            border = new PixelBorder(cell);
            coverage = new Coverage(fineCell, SCALE);
            isJoined = (x, y) => colors.IsJoined(layer, x, y);
            addLine = coverage.Add;
            draw = corners => outline.Draw(corners, addLine);
            isInk = new bool[cell * cell];
            covered = new float[fineCell * fineCell];
            coveredAbove = new float[fineCell * fineCell];
            sums = new Vector3[fineCell * fineCell];
        }

        /// <returns>
        /// The font's picture, <see cref="SCALE"/> times as wide and high. One that is no picture of letters with a palette
        /// is given back as it is, and null for null.
        /// </returns>
        public static Picture Trace(Picture sheet)
        {
            if (sheet?.Numbers == null || sheet.Width != sheet.Height || sheet.Width % LETTERS_IN_ROW != 0
                || sheet.Width <= LETTERS_IN_ROW)
            {
                return sheet;
            }

            return new LetterTracer(sheet).Trace();
        }

        private Picture Trace()
        {
            for (int at = 0; at < LETTERS_IN_ROW * LETTERS_IN_ROW; at++)
            {
                TraceLetter(at % LETTERS_IN_ROW, at / LETTERS_IN_ROW);
            }

            return new Picture(sheet.Width * SCALE, sheet.Height * SCALE, pixels, true, isTraced: true);
        }

        private void TraceLetter(int column, int line)
        {
            colors.Read(sheet, column * cell, line * cell);
            if (colors.Count == 0)
            {
                return;
            }

            Array.Clear(coveredAbove, 0, coveredAbove.Length);
            Array.Clear(sums, 0, sums.Length);
            for (layer = colors.Count - 1; layer >= 0; layer--)
            {
                AddShape();
            }

            for (int at = 0; at < sums.Length; at++)
            {
                if (coveredAbove[at] > 0f)
                {
                    int pixel = (line * fineCell + at / fineCell) * sheet.Width * SCALE + column * fineCell + at % fineCell;
                    Write(pixel * Picture.PIXEL_SIZE, sums[at] / coveredAbove[at], coveredAbove[at]);
                }
            }
        }

        // A shape shows its colour where no brighter one lies over it. A brighter one is never cut off by a darker one:
        // where their outlines differ, the darker one gives way.
        private void AddShape()
        {
            colors.FindShape(layer, isInk);
            coverage.Clear();
            border.Follow(isInk, isJoined, draw);
            coverage.Read(covered);
            Vector3 color = colors[layer];
            for (int at = 0; at < covered.Length; at++)
            {
                float all = Math.Max(coveredAbove[at], Math.Min(covered[at], 1f));
                sums[at] += color * (all - coveredAbove[at]);
                coveredAbove[at] = all;
            }
        }

        private void Write(int to, Vector3 color, float alpha)
        {
            pixels[to] = Rounded(color.X);
            pixels[to + 1] = Rounded(color.Y);
            pixels[to + 2] = Rounded(color.Z);
            pixels[to + ALPHA] = Rounded(alpha * MOST);
        }

        private static byte Rounded(float number) => (byte)(number + 0.5f);
    }
}
