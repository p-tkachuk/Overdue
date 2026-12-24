using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// What can be seen of a map from one place at a time, so that the rest need not be drawn. Asked from one thread. Made
    /// by the part Maps; asked by Unity/Levels.
    /// </summary>
    public interface ISight
    {
        /// <summary>
        /// Looks from a place. All other questions are about it until the next time. Which way one looks does not matter.
        /// </summary>
        /// <param name="open">
        /// The numbers of the passages that are open. A map is divided by doors that shut tight, and what lies behind
        /// one that is shut is not seen. Null when all are open, as in a map that is shown without its doors.
        /// </param>
        /// <returns>Whether <see cref="CanSee(Face)"/> may give other answers than after the last time.</returns>
        bool LookFrom(Vector3 eye, ISet<int> open);

        /// <summary>Whether a face of the world can be seen. Those of other bodies are asked for by their boxes.</summary>
        bool CanSee(Face face);

        /// <summary>Whether something in a box can be seen: a person, a door, a thing.</summary>
        bool CanSee(Vector3 lowest, Vector3 highest);

        /// <summary>
        /// The pieces of the sky to draw, behind everything else that is nearer. The next call fills the same list anew.
        /// </summary>
        /// <param name="sides">
        /// The sides of the view; each keeps what is in front of it. What is outside of one is not seen.
        /// </param>
        IReadOnlyList<SkyPiece> SkyWithin(IReadOnlyList<Plane> sides, Sky sky);
    }

    /// <summary>A rectangle on one side of the box that the sky is painted on. The eye is always in its middle.</summary>
    public readonly struct SkyPiece
    {
        public SkyPiece(int side, SkyCorner first, SkyCorner second, SkyCorner third, SkyCorner fourth)
        {
            Side = side;
            First = first;
            Second = second;
            Third = third;
            Fourth = fourth;
        }

        /// <summary>The index of the side's picture in <see cref="Sky.Pictures"/>.</summary>
        public int Side { get; }

        /// <summary>The corners go round the rectangle, clockwise as seen from the eye.</summary>
        public SkyCorner First { get; }

        public SkyCorner Second { get; }

        public SkyCorner Third { get; }

        public SkyCorner Fourth { get; }
    }

    /// <summary>A corner of a piece of the sky.</summary>
    public readonly struct SkyCorner
    {
        public SkyCorner(Vector3 way, Vector2 onPicture)
        {
            Way = way;
            OnPicture = onPicture;
        }

        /// <summary>From the eye to the corner, in map units, before the sky is turned.</summary>
        public Vector3 Way { get; }

        /// <summary>
        /// Where it is on the side's picture: (0, 0) is its top left corner and (1, 1) its bottom right one.
        /// </summary>
        public Vector2 OnPicture { get; }
    }
}
