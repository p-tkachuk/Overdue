using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// The way of a bar from its place at the left to the head of its page, and back: to the right, up, and to the
    /// right again. It moves the bar, and paints the way as far as it has been ridden.
    /// </summary>
    internal sealed class BarRide
    {
        private const string ALONG = "fs_dothor", UPWARD = "fs_dotvert", CORNER = "fs_nub";

        // Where the way turns up, how high it turns to the right again, and where it ends.
        private const int TURN = 160, HEAD = 10, END = 250;

        // How far the bar is above the way, and a corner to the left of it and above it.
        private const int BAR_ABOVE = 7, CORNER_OFF = 2;

        // How far a step goes, which is also the size of the pictures of the way.
        private const int STEP = 16;

        private const float STEP_SECONDS = 0.01f;

        private readonly MenuTools tools;
        private readonly PushButton bar;
        private readonly int left;
        private readonly int foot;

        // How much of the way lies before the end of each of its parts.
        private readonly int[] ends;

        // How much of the way lies behind the bar.
        private int ridden;
        private float waited;

        /// <param name="bar">It stands at its place at the left, where the way begins.</param>
        public BarRide(MenuTools tools, PushButton bar)
        {
            this.tools = tools;
            this.bar = bar;
            left = bar.X;
            foot = bar.Y + BAR_ABOVE;
            int first = TURN - left, second = first + foot - HEAD;
            ends = new[] { first, second, second + END - TURN };
        }

        /// <summary>Whether it rides back to its place, or is there again.</summary>
        public bool IsBack { get; private set; }

        /// <summary>From now on it rides back.</summary>
        public void TurnBack()
        {
            IsBack = true;
            waited = 0f;
        }

        /// <summary>One frame of a bar that has not arrived yet.</summary>
        /// <returns>Whether it has arrived now.</returns>
        public bool Ride(float seconds)
        {
            waited += seconds;
            if (waited < STEP_SECONDS)
            {
                return false;
            }

            waited = 0f;
            ridden = IsBack ? StepBack() : StepOn();
            MoveBar();
            return ridden == (IsBack ? 0 : ends[^1]);
        }

        /// <summary>Adds the way as far as it has been ridden.</summary>
        public void Paint(List<Cutout> to)
        {
            PaintAlong(to, left, foot, Math.Min(ridden, ends[0]));
            int up = Math.Min(ridden, ends[1]) - ends[0];
            if (up > 0)
            {
                PaintUpward(to, foot - up, up);
                tools.Paint(to, CORNER, TURN - CORNER_OFF, foot - CORNER_OFF);
            }

            int last = ridden - ends[1];
            if (last > 0)
            {
                PaintAlong(to, TURN, HEAD, last);
                tools.Paint(to, CORNER, TURN - CORNER_OFF, HEAD - CORNER_OFF);
            }
        }

        // No step goes round a corner.
        private int StepOn() => Math.Min(ridden + STEP, Array.Find(ends, end => end > ridden));

        private int StepBack() => Math.Max(ridden - STEP, Array.FindLast(ends, end => end < ridden));

        private void MoveBar()
        {
            bar.X = ridden <= ends[0] ? left + ridden : TURN + Math.Max(ridden - ends[1], 0);
            bar.Y = foot - Math.Clamp(ridden - ends[0], 0, foot - HEAD) - BAR_ABOVE;
        }

        private void PaintAlong(List<Cutout> to, int x, int y, int length)
        {
            for (int at = 0; at < length; at += STEP)
            {
                PaintPiece(to, ALONG, new Vector2(x + at, y), new Vector2(Math.Min(STEP, length - at), STEP));
            }
        }

        private void PaintUpward(List<Cutout> to, int top, int length)
        {
            for (int at = 0; at < length; at += STEP)
            {
                PaintPiece(to, UPWARD, new Vector2(TURN, top + at), new Vector2(STEP, Math.Min(STEP, length - at)));
            }
        }

        private void PaintPiece(List<Cutout> to, string picture, Vector2 from, Vector2 size) =>
            tools.Painter.Part(to, MenuTools.PathOf(picture), from, Vector2.Zero, size);
    }
}
