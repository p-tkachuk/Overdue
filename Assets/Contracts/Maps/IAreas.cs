using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// Which areas of a map are joined to that of one place at a time, and what is in sight from there. Doors that
    /// shut tight divide it, and what lies behind one that is shut is neither seen nor heard. Some are heard only
    /// while they are in sight. Asked from one thread. Made by the part Maps; asked by the part Sounds.
    /// </summary>
    public interface IAreas
    {
        /// <summary>Goes to a place. The other questions are about it until the next time.</summary>
        /// <param name="open">The numbers of the passages that are open; null when all are.</param>
        /// <returns>
        /// Whether other areas are joined now than before, or something else is in sight, so that the same box can
        /// have another answer.
        /// </returns>
        bool GoTo(Vector3 place, ISet<int> open);

        /// <summary>
        /// Whether something in a box is in an area that is joined to that of the place, whether it can be seen or not.
        /// What is wholly within walls is in none. From a place within walls everything is joined.
        /// </summary>
        bool AreJoinedTo(Vector3 lowest, Vector3 highest);

        /// <summary>
        /// Whether something in a box is in sight from near the place, as the map itself says what can be seen from
        /// where, whether a passage is shut or not. What is wholly within walls never is, and from a place deep
        /// within walls nothing is. In a map that does not say it, everything else is.
        /// </summary>
        bool IsInSight(Vector3 lowest, Vector3 highest);
    }
}
