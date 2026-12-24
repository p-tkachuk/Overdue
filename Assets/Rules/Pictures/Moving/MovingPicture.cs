using System;

namespace Overdue.Pictures
{
    /// <summary>What all moving pictures have in common while they are played.</summary>
    internal abstract class MovingPicture : IMovingPicture
    {
        // The program may have stood still for long: no more than this counts at a time.
        private const float LONGEST_STEP = 1f;

        /// <param name="first">How it looks when it starts.</param>
        protected MovingPicture(byte[] first)
        {
            Pixels = (byte[])first.Clone();
        }

        public byte[] Pixels { get; }

        public bool Advance(float seconds) => Move(Math.Min(seconds, LONGEST_STEP));

        public virtual bool GoTo(int frame) => false;

        /// <summary>Moves on by this many seconds, one at most.</summary>
        /// <returns>Whether the pixels may have changed.</returns>
        protected abstract bool Move(double seconds);
    }
}
