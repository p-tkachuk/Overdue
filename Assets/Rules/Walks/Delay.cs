namespace Overdue.Walks
{
    /// <summary>How long somebody has been held up on his way, by others or by what refuses his steps.</summary>
    internal sealed class Delay
    {
        // He has come nearer when it is by so much.
        private const float NEARER = 1f;

        private float nearest = float.PositiveInfinity;
        private int ticks;

        /// <summary>He goes somewhere else from now on, or all begins again.</summary>
        public void Forget()
        {
            nearest = float.PositiveInfinity;
            ticks = 0;
        }

        /// <summary>Takes in how far he still has to go over the ground.</summary>
        /// <param name="longest">For so many ticks he may be held up.</param>
        /// <returns>Whether it has been as long since he came nearer than ever before.</returns>
        public bool IsTooLong(float left, int longest)
        {
            if (left <= nearest - NEARER)
            {
                nearest = left;
                ticks = 0;
            }

            return ticks >= longest;
        }

        /// <summary>He has been held up in this tick.</summary>
        public void Count() => ticks++;
    }
}
