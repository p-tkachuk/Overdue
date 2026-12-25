namespace Overdue.Walks
{
    /// <summary>How long others have kept somebody from the place to which he was sent.</summary>
    internal sealed class Delay
    {
        // Ten seconds of going out of the way of others.
        private const int LONGEST = 100;

        // He has come nearer when it is by so much.
        private const float NEARER = 1f;

        private float nearest = float.PositiveInfinity;
        private int ticks;

        /// <summary>He is sent somewhere else.</summary>
        public void Forget()
        {
            nearest = float.PositiveInfinity;
            ticks = 0;
        }

        /// <summary>Takes in how far he still has to go over the ground.</summary>
        /// <returns>Whether it has been too long since he came nearer than ever before.</returns>
        public bool IsTooLong(float left)
        {
            if (left <= nearest - NEARER)
            {
                nearest = left;
                ticks = 0;
            }

            return ticks >= LONGEST;
        }

        /// <summary>He has gone out of the way of somebody in this tick.</summary>
        public void Count() => ticks++;
    }
}
