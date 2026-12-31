using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map of two areas that meet at X = 1000, with a passage between them. One sees from each into the other
    /// unless it is told not to.
    /// </summary>
    internal sealed class TwoAreas : IAreas
    {
        public const int PASSAGE = 7;

        private const float BORDER = 1000f;

        private bool? isBeyond;
        private bool isOpen;
        private bool isHidden;

        /// <summary>How often somebody has asked whether a box is joined.</summary>
        public int Asked { get; private set; }

        /// <summary>Whether the other side is out of sight, with the passage open too.</summary>
        public bool HidesTheOtherSide { get; set; }

        public bool GoTo(Vector3 place, ISet<int> open)
        {
            (bool?, bool, bool) before = (isBeyond, isOpen, isHidden);
            (isBeyond, isOpen, isHidden) = (place.X > BORDER, open.Contains(PASSAGE), HidesTheOtherSide);
            return before != (isBeyond, isOpen, isHidden);
        }

        public bool AreJoinedTo(Vector3 lowest, Vector3 highest)
        {
            Asked++;
            return isOpen || IsOnThisSide(lowest, highest);
        }

        public bool IsInSight(Vector3 lowest, Vector3 highest) => !isHidden || IsOnThisSide(lowest, highest);

        private bool IsOnThisSide(Vector3 lowest, Vector3 highest) =>
            isBeyond == true ? highest.X > BORDER : lowest.X < BORDER;
    }
}
