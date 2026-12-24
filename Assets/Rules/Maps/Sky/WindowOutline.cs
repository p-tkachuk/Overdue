using System;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// The outline of a window as it looks from the eye to one side of the sky's box. It is used again for one after
    /// the other, and makes no garbage.
    /// </summary>
    /// <remarks>
    /// What a window covers of a side is bounded by pieces of the window's edges and of the side's. So it reaches as
    /// far as the outermost of three kinds of points: the window's corners on the side, the points where the window's
    /// edges cross those of the side, and the side's corners that are seen through the window. Nothing has to be cut
    /// for that.
    /// </remarks>
    internal sealed class WindowOutline
    {
        // How far beyond the side's edge a point is still on it. Without this one that is right in a corner of the box
        // could be lost to all three sides there.
        private const double SLACK = 1e-9;

        // The corners from the eye, along the axes, and the box around them.
        private readonly Way[] ways;
        private int count;
        private Way lowest;
        private Way highest;

        // The corners as they look to the side.
        private readonly Seen[] corners;

        private SkyWindow window;

        // How much the window's front looks to where the side's middle, its right and its top are.
        private double frontAhead;
        private double frontRight;
        private double frontTop;

        /// <param name="mostCorners">How many corners an outline has at most.</param>
        public WindowOutline(int mostCorners)
        {
            ways = new Way[mostCorners];
            corners = new Seen[mostCorners];
        }

        /// <summary>Goes on to another window.</summary>
        /// <param name="next">One that the eye is in front of.</param>
        public void Take(SkyWindow next, Vector3 eye)
        {
            window = next;
            count = next.Outline.Length;
            lowest = new Way(double.MaxValue, double.MaxValue, double.MaxValue);
            highest = new Way(double.MinValue, double.MinValue, double.MinValue);
            for (int number = 0; number < count; number++)
            {
                Vector3 corner = next.Outline[number];
                var way = new Way((double)corner.X - eye.X, (double)corner.Y - eye.Y, (double)corner.Z - eye.Z);
                ways[number] = way;
                lowest = new Way(Math.Min(lowest.X, way.X), Math.Min(lowest.Y, way.Y), Math.Min(lowest.Z, way.Z));
                highest = new Way(
                    Math.Max(highest.X, way.X), Math.Max(highest.Y, way.Y), Math.Max(highest.Z, way.Z));
            }
        }

        /// <returns>The smallest rectangle that holds what the window covers of a side.</returns>
        public SkyRectangle CoverOf(SkySide side)
        {
            SkyRectangle cover = SkyRectangle.Nothing;
            if (!MayCover(side))
            {
                return cover;
            }

            Look(side);
            Seen last = corners[count - 1];
            for (int number = 0; number < count; number++)
            {
                Seen corner = corners[number];
                IncludeIfOn(corner.Right, corner.Top, corner.Ahead, ref cover);
                IncludeCrossings(last, corner, ref cover);
                last = corner;
            }

            IncludeCornerIfSeen(-1, -1, ref cover);
            IncludeCornerIfSeen(-1, 1, ref cover);
            IncludeCornerIfSeen(1, -1, ref cover);
            IncludeCornerIfSeen(1, 1, ref cover);
            return cover;
        }

        // By the window's box, which saves most sides the closer look.
        private bool MayCover(SkySide side)
        {
            double ahead = Farthest(side.Middle);
            return ahead > 0
                && Farthest(side.Right) > -ahead && Farthest(-side.Right) > -ahead
                && Farthest(side.Top) > -ahead && Farthest(-side.Top) > -ahead;
        }

        // How far the box reaches along an axis or against it.
        private double Farthest(Vector3 axis) =>
            (axis.X > 0 ? highest.X : lowest.X) * axis.X + (axis.Y > 0 ? highest.Y : lowest.Y) * axis.Y
            + (axis.Z > 0 ? highest.Z : lowest.Z) * axis.Z;

        private void Look(SkySide side)
        {
            for (int number = 0; number < count; number++)
            {
                Way way = ways[number];
                corners[number] = new Seen(way.Along(side.Middle), way.Along(side.Right), way.Along(side.Top));
            }

            frontAhead = Vector3.Dot(side.Middle, window.Front);
            frontRight = Vector3.Dot(side.Right, window.Front);
            frontTop = Vector3.Dot(side.Top, window.Front);
        }

        // The four edges of the side are where what lies to the right or to the top is as far as what lies ahead.
        private static void IncludeCrossings(Seen from, Seen to, ref SkyRectangle cover)
        {
            for (int edge = -1; edge <= 1; edge += 2)
            {
                double before = from.Ahead - edge * from.Right;
                double after = to.Ahead - edge * to.Right;
                if (before < 0 != after < 0)
                {
                    double share = before / (before - after);
                    double ahead = Between(from.Ahead, to.Ahead, share);
                    IncludeIfOn(edge * ahead, Between(from.Top, to.Top, share), ahead, ref cover);
                }

                before = from.Ahead - edge * from.Top;
                after = to.Ahead - edge * to.Top;
                if (before < 0 != after < 0)
                {
                    double share = before / (before - after);
                    double ahead = Between(from.Ahead, to.Ahead, share);
                    IncludeIfOn(Between(from.Right, to.Right, share), edge * ahead, ahead, ref cover);
                }
            }
        }

        private static double Between(double from, double to, double share) => from + (to - from) * share;

        private static void IncludeIfOn(double right, double top, double ahead, ref SkyRectangle cover)
        {
            double limit = ahead * (1 + SLACK);
            if (ahead > 0 && Math.Abs(right) <= limit && Math.Abs(top) <= limit)
            {
                cover.Include(Math.Clamp(right / ahead, -1, 1), Math.Clamp(top / ahead, -1, 1));
            }
        }

        // The line from the eye to the corner is taken for a point, as if one looked along it, and it is counted how
        // often the outline passes on the right of it: an odd number of times when it goes round it.
        private void IncludeCornerIfSeen(int right, int top, ref SkyRectangle cover)
        {
            // The window lies behind the eye there, or the line only runs beside it.
            if (frontAhead + right * frontRight + top * frontTop >= 0)
            {
                return;
            }

            bool isWithin = false;
            Seen last = corners[count - 1];
            double lastBeside = last.Right - right * last.Ahead;
            double lastAbove = last.Top - top * last.Ahead;
            for (int number = 0; number < count; number++)
            {
                Seen corner = corners[number];
                double beside = corner.Right - right * corner.Ahead;
                double above = corner.Top - top * corner.Ahead;
                if (above > 0 != lastAbove > 0
                    && Between(lastBeside, beside, lastAbove / (lastAbove - above)) > 0)
                {
                    isWithin = !isWithin;
                }

                lastBeside = beside;
                lastAbove = above;
            }

            if (isWithin)
            {
                cover.Include(right, top);
            }
        }

        // Where a point lies from the eye.
        private readonly struct Way
        {
            public Way(double x, double y, double z)
            {
                X = x;
                Y = y;
                Z = z;
            }

            public double X { get; }

            public double Y { get; }

            public double Z { get; }

            public double Along(Vector3 axis) => axis.X * X + axis.Y * Y + axis.Z * Z;
        }

        // The same by how far it lies to the side's middle, to its right and to its top.
        private readonly struct Seen
        {
            public Seen(double ahead, double right, double top)
            {
                Ahead = ahead;
                Right = right;
                Top = top;
            }

            public double Ahead { get; }

            public double Right { get; }

            public double Top { get; }
        }
    }
}
