using System;
using System.Collections.Generic;

namespace Overdue.Particles
{
    /// <summary>How the first colour of a spray goes over to the second. It never changes.</summary>
    internal sealed class ColorChange
    {
        private const int SECOND = 1000;

        // In each part of a second it goes one hundredth of what is left for each full time that it is old.
        private const int TIME = 255;
        private const float SHARE = 0.01f;

        // How much of the first colour is left after so many parts of a second, until nothing is.
        private readonly float[] left;

        public ColorChange()
        {
            var shares = new List<float> { 1f };
            for (int part = 1; shares[part - 1] > 0f; part++)
            {
                var age = (int)(part * SECOND / Spray.PARTS);
                shares.Add(shares[part - 1] * (1f - MathF.Min(1f, age / TIME * SHARE)));
            }

            left = shares.ToArray();
        }

        /// <summary>How much of the first colour is left, from 1 to 0.</summary>
        /// <param name="parts">How many full sixtieths of a second old it is.</param>
        public float LeftAfter(long parts) => left[Math.Min(parts, left.Length - 1)];
    }
}
