namespace Overdue.Saves
{
    /// <summary>
    /// The whole number by which a block says what sound its entity makes, how loud it is, and how soon it gets lost
    /// with the distance.
    /// </summary>
    internal readonly struct SoundNumber
    {
        // Which of its bits are set beside the sound's number: for all, for a body that turns, for one on its way.
        public const int LASTING = 0x4000;
        public const int OF_WHEEL = 0x4400;
        public const int OF_WAY = 0x6400;

        // How loud it is and how soon it gets lost have a byte each.
        private const int LOUDNESS_STEP = 0x10000;
        private const int LOST_STEP = 0x1000000;
        private const double FULL_LOUDNESS = 255;
        private const double USUAL_LOUDNESS = 0.5;
        private const double LOST_PARTS = 63;

        // What gets lost sooner has no place in the byte.
        private const float MOST_LOST = 4f;

        private readonly int whole;
        private readonly float lost;

        /// <param name="saved">Has how loud its entity is, and how soon that gets lost.</param>
        /// <param name="sound">By the <see cref="SoundNames"/>.</param>
        /// <param name="bits">One of those above.</param>
        public SoundNumber(in SavedEntity saved, int sound, int bits)
        {
            double loudness = saved.Numbers.Number(EntityPlaces.LOUDNESS);
            if (loudness == 0)
            {
                loudness = USUAL_LOUDNESS;
            }

            float getsLost = saved.Numbers.Number(EntityPlaces.GETS_LOST);
            bool hasPlace = getsLost >= 0f && getsLost <= MOST_LOST;
            long all = sound + bits + LOUDNESS_STEP * (long)(FULL_LOUDNESS * loudness)
                + LOST_STEP * (long)(hasPlace ? LOST_PARTS * getsLost : 0);
            whole = unchecked((int)all);
            lost = hasPlace ? 0f : getsLost;
        }

        /// <summary>Writes it. A new one, of nothing, is silence.</summary>
        /// <param name="at">For the number.</param>
        /// <param name="lostAt">For how soon it gets lost, if that has no place in the number.</param>
        public void Write(Draft numbers, int at, int lostAt)
        {
            numbers.Whole(at, whole);
            numbers.Number(lostAt, lost);
        }
    }
}
