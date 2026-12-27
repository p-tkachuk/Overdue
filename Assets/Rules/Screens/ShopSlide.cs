using System;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Where the two sides of the screen are. Buying lies to the right of selling. They come from above, slide sideways
    /// so that the other one is seen, and go up again.
    /// </summary>
    internal sealed class ShopSlide
    {
        private const float SECONDS = 0.7f;
        private const double QUARTER_TURN = Math.PI / 2;
        private const int WIDTH = (int)Cutout.SCREEN_WIDTH;
        private const int HEIGHT = (int)Cutout.SCREEN_HEIGHT;

        private Way way = Way.In;
        private float passed;

        private enum Way
        {
            None,
            In,
            Out,
            ToSelling,
            ToBuying,
        }

        /// <summary>The top of both sides: 0 when they are at their place, and less above it.</summary>
        public int Top { get; private set; } = -HEIGHT;

        /// <summary>The left side of buying: 0 when it is seen, and the width of the screen when selling is.</summary>
        public int LeftOfBuying { get; private set; }

        public int LeftOfSelling => LeftOfBuying - WIDTH;

        /// <summary>Whether anything slides, the way out as well.</summary>
        public bool IsUnderway => way != Way.None;

        /// <summary>The player has left, and nothing can be done any more.</summary>
        public bool IsWayOut => way == Way.Out;

        /// <summary>The way out is over.</summary>
        public bool IsOut => IsWayOut && passed >= SECONDS;

        /// <summary>Begins to slide to one of the sides.</summary>
        public void GoTo(bool isSelling) => Begin(isSelling ? Way.ToSelling : Way.ToBuying);

        /// <summary>Begins the way out.</summary>
        public void GoOut() => Begin(Way.Out);

        /// <summary>Whether something is seen of what has its left side there.</summary>
        public bool IsInSight(int left) => Math.Abs(left) < WIDTH && Top > -HEIGHT;

        public void MoveOn(float seconds)
        {
            if (!IsUnderway)
            {
                return;
            }

            passed += seconds;
            Place(passed < SECONDS ? Math.Sin(QUARTER_TURN * passed / SECONDS) : 1);
            if (passed >= SECONDS && !IsWayOut)
            {
                way = Way.None;
            }
        }

        private void Begin(Way next)
        {
            way = next;
            passed = 0f;
        }

        // By how much of its way it has gone. What is behind the point is cut off, also below 0.
        private void Place(double share)
        {
            switch (way)
            {
                case Way.In:
                    Top = (int)(HEIGHT * share - HEIGHT);
                    break;
                case Way.Out:
                    Top = (int)(-HEIGHT * share);
                    break;
                case Way.ToSelling:
                    LeftOfBuying = (int)(WIDTH * Math.Sin(QUARTER_TURN * share));
                    break;
                case Way.ToBuying:
                    LeftOfBuying = (int)(WIDTH - WIDTH * Math.Sin(QUARTER_TURN * share));
                    break;
            }
        }
    }
}
