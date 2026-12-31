using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Animations
{
    /// <summary>
    /// How somebody is drawn from one frame to the next: how far he has come, and how far he has turned.
    /// </summary>
    internal sealed class Track
    {
        private const double HALF_CIRCLE = 180;
        private const double CIRCLE = 360;

        private double x;
        private double y;
        private double height;

        /// <param name="share">How far the time is from the last tick to the next.</param>
        public Track(Entity entity, float share)
        {
            Follow(entity, share);
            AlongX = AlongY = Rise = Turn = 0;
        }

        /// <summary>His way over the ground since the frame before, in units.</summary>
        public double AlongX { get; private set; }

        public double AlongY { get; private set; }

        /// <summary>How much higher he is than in the frame before.</summary>
        public double Rise { get; private set; }

        /// <summary>By how many degrees he has turned to the left since then.</summary>
        public double Turn { get; private set; }

        /// <summary>The way he faces, in degrees.</summary>
        public double Yaw { get; private set; }

        /// <summary>A frame is drawn.</summary>
        public void Follow(Entity entity, float share)
        {
            Vector3 before = entity.PlaceBefore;
            Vector3 place = entity.PlaceNext;
            double nowX = Between(before.X, place.X, share);
            double nowY = Between(before.Y, place.Y, share);
            double nowHeight = Between(before.Z, place.Z, share);
            double yawBefore = entity.AnglesBefore.Y;
            double yaw = yawBefore + ShorterWay(entity.AnglesNext.Y - yawBefore) * share;

            AlongX = nowX - x;
            AlongY = nowY - y;
            Rise = nowHeight - height;
            Turn = ShorterWay(yaw - Yaw);
            x = nowX;
            y = nowY;
            height = nowHeight;
            Yaw = yaw;
        }

        // It is exactly the one when both are the same, so that who stands still does not creep.
        private static double Between(double before, double now, float share) => before + (now - before) * share;

        private static double ShorterWay(double degrees) =>
            Math.Abs(degrees) <= HALF_CIRCLE ? degrees : Math.IEEERemainder(degrees, CIRCLE);
    }
}
