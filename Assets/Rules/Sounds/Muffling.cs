using System.Numerics;

namespace Overdue.Sounds
{
    /// <summary>
    /// What the walls leave of one sound from frame to frame. It goes over to what they leave now softly, so that
    /// nobody hears a step when one walks around a corner.
    /// </summary>
    internal struct Muffling
    {
        private bool isKnown;
        private Vector3 ear;
        private Vector3 place;

        // What the walls leave between those two, and what is heard of it so far.
        private float goal;
        private float share;

        /// <summary>
        /// The share for this frame. The walls are only looked at when the ear or the sound has moved.
        /// </summary>
        /// <param name="isStill">Whether the sound stands still, so that nothing goes over.</param>
        public float Frame(Walls walls, Vector3 place, bool isStill)
        {
            if (!isKnown || walls.Ear != ear || place != this.place)
            {
                ear = walls.Ear;
                this.place = place;
                goal = walls.Leave(place);
            }

            if (!isKnown)
            {
                isKnown = true;
                share = goal;
            }
            else if (!isStill)
            {
                share += (goal - share) * walls.Settled;
            }

            return share;
        }

        /// <summary>For a sound that nobody hears: when one does again, it has at once what the walls leave.</summary>
        public void Forget() => isKnown = false;
    }
}
