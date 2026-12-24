using System;

namespace Overdue.Chance
{
    /// <summary>
    /// The one source of random numbers. Held by Play and handed to the parts that need it; a test starts it with a
    /// number, and gets the same row each time.
    /// </summary>
    public sealed class Dice
    {
        // As many steps as a float has between 0.5 and 1, so that no share is rounded up to 1.
        private const int STEPS = 1 << 24;

        private readonly Random random;

        public Dice(int seed)
        {
            random = new Random(seed);
        }

        /// <summary>A number from 0 up to and without 1, each as likely as the next.</summary>
        public float Share() => random.Next(STEPS) / (float)STEPS;

        /// <summary>A whole number from 0 up to and without this one, each as likely as the next.</summary>
        public int Below(int end) => random.Next(end);
    }
}
