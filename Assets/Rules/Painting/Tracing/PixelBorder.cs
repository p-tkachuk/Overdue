using System;
using System.Collections.Generic;

namespace Overdue.Painting
{
    /// <summary>
    /// Goes round the pixels of a letter along their sides, with the letter on its right, and so round each hole in it the
    /// other way. Pixels that touch by a corner alone belong together where the caller says so, as a thin slant is made
    /// of nothing else. Where they do not, the ground between them does.
    /// </summary>
    internal sealed class PixelBorder
    {
        // To the right, down, to the left and up.
        private static readonly IReadOnlyList<(int X, int Y)> WAYS = new[] { (1, 0), (0, 1), (-1, 0), (0, -1) };

        private readonly int side;
        private readonly List<BorderCorner> corners = new List<BorderCorner>();

        // The pixels along whose upper side somebody has gone. Every way round has such a side.
        private readonly bool[] isPassed;

        /// <param name="side">How many pixels the square is wide and high in which the letter stands.</param>
        public PixelBorder(int side)
        {
            this.side = side;
            isPassed = new bool[side * side];
        }

        /// <summary>Gives the corners of each way round, in a list that is good until the next one is given.</summary>
        /// <param name="isInk">The pixels, row by row.</param>
        /// <param name="isJoined">
        /// Whether the two pixels belong together that touch by a corner alone where four pixels meet, so many from the
        /// left and from the top.
        /// </param>
        public void Follow(bool[] isInk, Func<int, int, bool> isJoined, Action<IReadOnlyList<BorderCorner>> take)
        {
            Array.Clear(isPassed, 0, isPassed.Length);
            for (int at = 0; at < isInk.Length; at++)
            {
                (int x, int y) = (at % side, at / side);
                if (isInk[at] && !isPassed[at] && !IsInk(isInk, x, y - 1))
                {
                    GoRound(isInk, isJoined, x, y);
                    take(corners);
                }
            }
        }

        private void GoRound(bool[] isInk, Func<int, int, bool> isJoined, int startX, int startY)
        {
            corners.Clear();
            (int x, int y, int way) = (startX, startY, 0);
            do
            {
                if (way == 0)
                {
                    isPassed[y * side + x] = true;
                }

                x += WAYS[way].X;
                y += WAYS[way].Y;
                bool goesOn = IsAhead(isInk, x, y, way, 1);
                bool isLoose = !goesOn && IsAhead(isInk, x, y, way, -1);
                if (IsAhead(isInk, x, y, way, -1) && (goesOn || isJoined(x, y)))
                {
                    way = (way + WAYS.Count - 1) % WAYS.Count;
                    corners.Add(new BorderCorner(x, y, isInner: true, isLoose));
                }
                else if (!goesOn)
                {
                    way = (way + 1) % WAYS.Count;
                    corners.Add(new BorderCorner(x, y, isInner: false, isLoose));
                }
            }
            while (x != startX || y != startY || way != 0);
        }

        // Whether the pixel ahead is one of the letter, on the right hand (1) or on the left (-1).
        private bool IsAhead(bool[] isInk, int x, int y, int way, int hand)
        {
            (int aheadX, int aheadY) = WAYS[way];
            (int asideX, int asideY) = (-aheadY * hand, aheadX * hand);
            return IsInk(isInk, x + (aheadX + asideX - 1) / 2, y + (aheadY + asideY - 1) / 2);
        }

        private bool IsInk(bool[] isInk, int x, int y) =>
            x >= 0 && y >= 0 && x < side && y < side && isInk[y * side + x];
    }

    /// <summary>Where the border of a letter's pixels turns.</summary>
    internal readonly struct BorderCorner
    {
        public BorderCorner(int x, int y, bool isInner, bool isLoose)
        {
            X = x;
            Y = y;
            IsInner = isInner;
            IsLoose = isLoose;
        }

        public int X { get; }

        public int Y { get; }

        /// <summary>Whether the letter lies around it, and not the ground.</summary>
        public bool IsInner { get; }

        /// <summary>
        /// Whether two pixels touch here that have nothing else in common. At an inner corner they belong together, at
        /// any other one the ground between them does.
        /// </summary>
        public bool IsLoose { get; }
    }
}
