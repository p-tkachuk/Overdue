using System;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Orders
{
    /// <summary>
    /// What an eye sees in the picture of 640 by 480 in which the dialogs reckon, from its upper left corner.
    /// </summary>
    internal readonly struct EyeView
    {
        // The middle of the picture, where all is that lies straight ahead.
        private const double MIDDLE_X = 320.0;
        private const double MIDDLE_Y = 240.0;

        private const double HALF_IN_RADIANS = Math.PI / 360.0;

        // Divided by the angle of view it is how far ahead a place has to be to show.
        private const double NEAREST = 180.0;

        private readonly Vector3 place;
        private readonly Ways ways;

        // So many units ahead of the eye a point of the picture is as wide as a unit.
        private readonly double near;
        private readonly double nearest;

        public EyeView(in Eye eye)
        {
            place = eye.Place;
            ways = new Ways(eye.Angles);
            near = MIDDLE_X / Math.Tan(eye.FieldOfView * HALF_IN_RADIANS);
            nearest = NEAREST / eye.FieldOfView;
        }

        /// <summary>Where a place shows, also beside the picture.</summary>
        /// <returns>False if it is behind the eye or too near to show.</returns>
        public bool TryShow(Vector3 what, out Spot spot)
        {
            Vector3 way = what - place;
            double ahead = Vector3.Dot(way, ways.Ahead);
            if (!(ahead >= nearest))
            {
                spot = default;
                return false;
            }

            double scale = near / ahead;
            spot = new Spot(
                MIDDLE_X + scale * Vector3.Dot(way, ways.Right), MIDDLE_Y - scale * Vector3.Dot(way, ways.Up), scale);
            return true;
        }

        /// <summary>The way from the eye through a point of the picture, as long as it is one unit ahead.</summary>
        public Vector3 Through(double x, double y) =>
            ways.Ahead + ways.Right * (float)((x - MIDDLE_X) / near) + ways.Up * (float)((MIDDLE_Y - y) / near);
    }

    /// <summary>A point of the picture where something shows.</summary>
    internal readonly struct Spot
    {
        public Spot(double x, double y, double scale)
        {
            X = x;
            Y = y;
            Scale = scale;
        }

        public double X { get; }

        public double Y { get; }

        /// <summary>How large a unit shows there that lies across the way ahead.</summary>
        public double Scale { get; }
    }
}
