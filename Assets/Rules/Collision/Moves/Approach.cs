using System;
using static Overdue.Collision.Vector3d;

namespace Overdue.Collision
{
    /// <summary>What comes of a move and one solid.</summary>
    internal enum Encounter
    {
        /// <summary>The solid lets it through.</summary>
        None,

        /// <summary>The box begins in the solid, which does not stop it.</summary>
        BeginsInside,

        /// <summary>The solid stops it.</summary>
        Stops,
    }

    /// <summary>
    /// How a box on its way comes near to one solid. Used for one solid after the other, so that it leaves no garbage.
    ///
    /// The box is as far outside of the solid as it is before the side that it is farthest before. Its height over each
    /// side changes evenly on a straight way, so the greatest of these heights is a convex function of the time: once
    /// it no longer falls, it never falls again.
    /// </summary>
    internal sealed class Approach
    {
        /// <summary>The sides that a turned solid can have besides its own: two along each axis.</summary>
        public const int MOST_ADDED = 6;

        // So far before a side a move ends.
        private const double GAP = 1.0 / 32;

        // Nearer than this it does not come to a side that it is moving towards; between the two is only rounding.
        private const double NEAREST = GAP - 0.001;

        // What double precision may be wrong by, and more.
        private const double TINY = 1e-9;

        // Two sides look the same way when none of the numbers of their directions differs by more, and lie as far out
        // when their distances do not either.
        private const double SAME_DIRECTION = 1e-5;
        private const double SAME_DISTANCE = 0.005;

        // The box's height over one side: where it begins, and by how much it has changed at the end.
        private readonly struct Height
        {
            public readonly FlatSide Side;
            public readonly double AtStart;
            public readonly double Change;

            public Height(in FlatSide side, double atStart, double change)
            {
                Side = side;
                AtStart = atStart;
                Change = change;
            }

            public double At(double time) => AtStart + Change * time;
        }

        private readonly Height[] heights;
        private int count;

        /// <param name="mostSides">The most sides that a solid has, with those that are added to it.</param>
        public Approach(int mostSides)
        {
            heights = new Height[mostSides];
        }

        /// <summary>When the box is stopped.</summary>
        public double Time { get; private set; }

        /// <summary>The number of the side that stops it, in the order in which they were added.</summary>
        public int SideNumber { get; private set; }

        /// <summary>The side that stops it.</summary>
        public FlatSide Side => heights[SideNumber].Side;

        /// <summary>Whether it is in the solid at the end of the way. Asked of one that begins there.</summary>
        public bool EndsInside => HeightAt(FindHighest(1), 1) <= 0;

        /// <summary>Begins with another solid.</summary>
        public void Clear() => count = 0;

        /// <summary>
        /// Adds a side of the solid. False when the box begins before this side and does not come nearer to it, or not
        /// too near: then the solid lets it through, whatever its other sides are.
        /// </summary>
        /// <param name="path">Counted from the same zero as the side's distance.</param>
        public bool Add(in FlatSide side, in Path path)
        {
            Vector3d normal = side.Normal;
            // The corner of the box that is lowest over this side.
            double corner = normal.X * (normal.X > 0 ? path.Lowest.X : path.Highest.X)
                + normal.Y * (normal.Y > 0 ? path.Lowest.Y : path.Highest.Y)
                + normal.Z * (normal.Z > 0 ? path.Lowest.Z : path.Highest.Z);
            double atStart = Dot(normal, path.From) + corner - side.Distance;
            double change = Dot(normal, path.Way);
            if (atStart > 0 && atStart + change >= Math.Min(atStart, NEAREST))
            {
                return false;
            }

            heights[count++] = new Height(side, atStart, change);
            return true;
        }

        /// <summary>Whether a side was added that looks the same way and lies as far out, or less far.</summary>
        public bool HasSideLike(in FlatSide other)
        {
            for (int side = 0; side < count; side++)
            {
                FlatSide known = heights[side].Side;
                Vector3d difference = known.Normal - other.Normal;
                if (Math.Abs(difference.X) <= SAME_DIRECTION && Math.Abs(difference.Y) <= SAME_DIRECTION
                    && Math.Abs(difference.Z) <= SAME_DIRECTION && known.Distance <= other.Distance + SAME_DISTANCE)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>What comes of it, when all sides of the solid are added.</summary>
        public Encounter Meet()
        {
            // Only a damaged file has a solid without sides.
            if (count == 0)
            {
                return Encounter.None;
            }

            int side = FindHighest(0);
            if (HeightAt(side, 0) <= 0)
            {
                return Encounter.BeginsInside;
            }

            double time = 0;
            if (!ComesDownTo(GAP, ref time, ref side))
            {
                return Encounter.None;
            }

            Time = time;
            SideNumber = side;
            return ComesDownTo(NEAREST, ref time, ref side) ? Encounter.Stops : Encounter.None;
        }

        // Goes on from a time to when the box is only so high over the solid, and to the side it is over then. False
        // when it never is before the end of the way.
        //
        // Each step goes to when the box is that high over the side that it is highest over. If it is still higher over
        // another one then, that one falls less steeply. So no side comes up again.
        private bool ComesDownTo(double height, ref double time, ref int side)
        {
            for (int step = 0; step <= count; step++)
            {
                int highest = FindHighest(time);
                double above = HeightAt(highest, time) - height;
                if (above <= TINY)
                {
                    return true;
                }

                double change = heights[highest].Change;
                if (change >= 0)
                {
                    return false;
                }

                time += above / -change;
                side = highest;
                if (time > 1)
                {
                    return false;
                }
            }

            return true;
        }

        private double HeightAt(int side, double time) => heights[side].At(time);

        private int FindHighest(double time)
        {
            int highest = 0;
            double greatest = double.NegativeInfinity;
            for (int side = 0; side < count; side++)
            {
                double height = heights[side].At(time);
                if (height > greatest)
                {
                    greatest = height;
                    highest = side;
                }
            }

            return highest;
        }
    }
}
