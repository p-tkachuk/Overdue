namespace Overdue.Battles
{
    /// <summary>
    /// How the net rises with each click on the command to step. Until the first one there is nothing of it.
    /// </summary>
    internal sealed class NetRise
    {
        private const float DEPTH = 32f;

        // What is left of the way after a frame, however long that is.
        private const float LEFT = 0.8f;

        // From so near it is there at once.
        private const float NEAR = 1f;

        private Battle battle;
        private int clicks;

        /// <summary>How high the beams are, and how low what stands on the spots: from below 0 to 0.</summary>
        public float Height { get; private set; } = -DEPTH;

        /// <summary>How strongly it is seen, from 0 to 1.</summary>
        public float Share => (Height + DEPTH) / DEPTH;

        /// <summary>One frame of a fight, whether the net is seen or not.</summary>
        public void Follow(Battle now)
        {
            if (now != battle || now.StepClicks != clicks)
            {
                battle = now;
                clicks = now.StepClicks;
                Height = -DEPTH;
            }

            if (clicks != 0)
            {
                Height *= LEFT;
                if (Height > -NEAR)
                {
                    Height = 0f;
                }
            }
        }
    }
}
