using System;
using System.Numerics;

namespace Overdue.Collision
{
    /// <summary>
    /// The straight way of an upright box. Times on it go from 0, where it begins, to 1, where it is to end.
    /// </summary>
    internal readonly struct Path
    {
        // What is looked for near the way may be this far off. More than a move ever stops before a side.
        private const double MARGIN = 1.0 / 16;

        // The upright box around all that the box comes through on its way, and the margin.
        private readonly Vector3d farLowest;
        private readonly Vector3d farHighest;

        /// <param name="lowest">The lowest corner of the box around its place.</param>
        public Path(in Vector3d from, in Vector3d way, in Vector3d lowest, in Vector3d highest)
        {
            From = from;
            Way = way;
            Lowest = lowest;
            Highest = highest;
            farLowest = new Vector3d(
                from.X + lowest.X + Math.Min(way.X, 0) - MARGIN, from.Y + lowest.Y + Math.Min(way.Y, 0) - MARGIN,
                from.Z + lowest.Z + Math.Min(way.Z, 0) - MARGIN);
            farHighest = new Vector3d(
                from.X + highest.X + Math.Max(way.X, 0) + MARGIN, from.Y + highest.Y + Math.Max(way.Y, 0) + MARGIN,
                from.Z + highest.Z + Math.Max(way.Z, 0) + MARGIN);
        }

        public Vector3d From { get; }

        /// <summary>From where it begins to where it is to end.</summary>
        public Vector3d Way { get; }

        public Vector3d Lowest { get; }

        public Vector3d Highest { get; }

        /// <summary>Whether the box has no size.</summary>
        public bool IsLine => Lowest.X == Highest.X && Lowest.Y == Highest.Y && Lowest.Z == Highest.Z;

        /// <summary>The same way counted from somewhere else.</summary>
        public Path CountedFrom(in Vector3d zero) => new Path(From - zero, Way, Lowest, Highest);

        /// <summary>
        /// The same way in the coordinates of a body. Where the body is turned, the box is not upright any more, and
        /// this one is an upright box around it.
        /// </summary>
        public Path SeenFrom(in Stand stand)
        {
            if (!stand.IsTurned)
            {
                return CountedFrom(stand.Place);
            }

            Vector3d middle = stand.Undo((Lowest + Highest) * 0.5);
            Vector3d half = (Highest - Lowest) * 0.5;
            Vector3d alongX = stand.Undo(new Vector3d(half.X, 0, 0));
            Vector3d alongY = stand.Undo(new Vector3d(0, half.Y, 0));
            Vector3d alongZ = stand.Undo(new Vector3d(0, 0, half.Z));
            var reach = new Vector3d(
                Math.Abs(alongX.X) + Math.Abs(alongY.X) + Math.Abs(alongZ.X),
                Math.Abs(alongX.Y) + Math.Abs(alongY.Y) + Math.Abs(alongZ.Y),
                Math.Abs(alongX.Z) + Math.Abs(alongY.Z) + Math.Abs(alongZ.Z));
            return new Path(stand.Undo(From - stand.Place), stand.Undo(Way), middle - reach, middle + reach);
        }

        /// <summary>
        /// Whether the box comes near some bounds before a time. It may say so of some that it only nearly comes near
        /// to, and never leaves one out.
        /// </summary>
        /// <param name="place">Where the zero of the bounds stands.</param>
        public bool ComesNear(Vector3 place, in Bounds bounds, double until) =>
            !IsFarFrom(place, bounds) && CountedFrom(place).ComesNear(bounds, until);

        /// <summary>The same for bounds that are counted from the same zero as the way.</summary>
        public bool ComesNear(in Bounds bounds, double until)
        {
            // The part of the time in which it is near along all axes so far.
            double start = 0;
            double end = until;
            return IsNear(
                    From.X, Way.X, bounds.Lowest.X - Highest.X, bounds.Highest.X - Lowest.X, ref start, ref end)
                && IsNear(
                    From.Y, Way.Y, bounds.Lowest.Y - Highest.Y, bounds.Highest.Y - Lowest.Y, ref start, ref end)
                && IsNear(
                    From.Z, Way.Z, bounds.Lowest.Z - Highest.Z, bounds.Highest.Z - Lowest.Z, ref start, ref end);
        }

        // Whether some bounds are far from all of the way. This is told quickly, of most that are far off.
        private bool IsFarFrom(Vector3 place, in Bounds bounds) =>
            place.X + (double)bounds.Lowest.X > farHighest.X || place.X + (double)bounds.Highest.X < farLowest.X
            || place.Y + (double)bounds.Lowest.Y > farHighest.Y || place.Y + (double)bounds.Highest.Y < farLowest.Y
            || place.Z + (double)bounds.Lowest.Z > farHighest.Z || place.Z + (double)bounds.Highest.Z < farLowest.Z;

        // Cuts the time down to when the place is between two numbers along one axis; false when nothing is left.
        private static bool IsNear(
            double from, double way, double low, double high, ref double start, ref double end)
        {
            low -= MARGIN;
            high += MARGIN;
            double to = from + way * end;
            if ((from < low && to < low) || (from > high && to > high))
            {
                return false;
            }

            if (way == 0)
            {
                return true;
            }

            double atLow = (low - from) / way;
            double atHigh = (high - from) / way;
            start = Math.Max(start, Math.Min(atLow, atHigh));
            end = Math.Min(end, Math.Max(atLow, atHigh));
            return start <= end;
        }
    }
}
