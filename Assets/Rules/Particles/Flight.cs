using System;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>
    /// How something flies that is pulled, and that the air holds. The way is reckoned from its beginning each time, so
    /// the length of the frames does not matter.
    /// </summary>
    internal readonly struct Flight
    {
        // Air that holds less than this is none: in a minute it would make a difference of less than a hundredth.
        private const double LEAST_RESISTANCE = 0.00001;

        private readonly Vector3 pull;
        private readonly double resistance;

        // One divided by it; 0 without any.
        private readonly double hold;

        /// <param name="pull">By how much it gets faster in each second, in units a second.</param>
        /// <param name="resistance">Which part of its speed the air takes from it in each second.</param>
        public Flight(Vector3 pull, double resistance)
        {
            this.pull = pull;
            bool isFree = Math.Abs(resistance) < LEAST_RESISTANCE;
            this.resistance = isFree ? 0.0 : resistance;
            hold = isFree ? 0.0 : 1.0 / resistance;
        }

        /// <summary>How far it has come from where it began.</summary>
        /// <param name="velocity">With which it began.</param>
        public Vector3 Way(Vector3 velocity, float seconds)
        {
            if (resistance == 0.0)
            {
                return velocity * seconds + pull * (seconds * seconds / 2f);
            }

            // For how long it would have to fly without air to get as far.
            double free = (1.0 - Math.Exp(-resistance * seconds)) * hold;
            return velocity * (float)free + pull * (float)((seconds - free) * hold);
        }
    }
}
