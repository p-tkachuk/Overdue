using System.Numerics;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>
    /// The box that glides to whom it is aimed at, from whom it was aimed at before, be it in an earlier battle.
    /// </summary>
    internal sealed class MarkGlide
    {
        // Which part of the way that is left it goes in a frame, however long that is.
        private const float SHARE = 0.6f;

        // In x and y it is where somebody would stand, in z at the top of his box.
        private Vector3 place;

        // Those of the last one to whom it went.
        private Vector3 lowest;
        private Vector3 highest;

        public MarkBox Box
        {
            get
            {
                Vector3 foot = place - new Vector3(0f, 0f, highest.Z);
                return new MarkBox(foot + lowest, foot + highest);
            }
        }

        /// <summary>One frame on the way to somebody.</summary>
        public void Follow(Entity body)
        {
            lowest = body.Lowest;
            highest = body.Highest;
            Vector3 goal = body.Place + new Vector3(0f, 0f, highest.Z);
            place += (goal - place) * SHARE;
        }
    }
}
