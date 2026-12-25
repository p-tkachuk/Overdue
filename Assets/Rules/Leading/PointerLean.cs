using System;

namespace Overdue.Leading
{
    /// <summary>How the floating pointer leans to a side as it is moved.</summary>
    internal sealed class PointerLean
    {
        // Up to so far it counts as resting, and beyond the other as moved fast, in units of the picture in a frame.
        private const int RESTING = 2;
        private const int SLOW = 10;

        // In degrees.
        private const int MOST = 25;
        private const int FIRST_SLOW = 2;
        private const int FIRST_FAST = 5;
        private const int MORE_SLOW = 1;
        private const int MORE_FAST = 2;
        private const int LESS_RESTING = 2;
        private const int LESS_BACK = 5;

        /// <summary>From -25 to 25, positive to the right.</summary>
        public int Degrees { get; private set; }

        /// <summary>One frame.</summary>
        /// <param name="right">How far the pointer went to the right in it.</param>
        public void Move(int right)
        {
            if (Degrees == 0)
            {
                int way = Math.Abs(right);
                Degrees = way <= RESTING ? 0 : Math.Sign(right) * (way <= SLOW ? FIRST_SLOW : FIRST_FAST);
                return;
            }

            // On to the side that it leans to; less than 0 is back.
            int side = Math.Sign(Degrees);
            int on = right * side;
            Degrees = on < -SLOW ? 0 : Math.Clamp(Degrees + side * MoreAfter(on), -MOST, MOST);
        }

        private static int MoreAfter(int on)
        {
            if (on > SLOW)
            {
                return MORE_FAST;
            }

            if (on > RESTING)
            {
                return MORE_SLOW;
            }

            return on >= -RESTING ? -LESS_RESTING : -LESS_BACK;
        }
    }
}
