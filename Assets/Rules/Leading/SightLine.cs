using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Leading
{
    /// <summary>A line from the view into the level, to find what is before it.</summary>
    internal readonly struct SightLine
    {
        // How long a line is for each degree of the angle of view: one through a spot of the picture, along the way the
        // view looks, and one straight ahead.
        private const double THROUGH_PICTURE = 10;
        private const double AHEAD = 25;

        // The middle of the picture. From there to each of its sides it is as far as MIDDLE_ACROSS says, and a unit up
        // or down is as long as one across.
        private const double MIDDLE_ACROSS = 320;
        private const double MIDDLE_DOWN = 240;

        private const double TO_RADIANS = Math.PI / 180;

        private const Matter IN_THE_WAY = Matter.Solid | Matter.Window;

        private readonly Vector3 from;
        private readonly Vector3 way;

        private SightLine(Vector3 from, Vector3 way)
        {
            this.from = from;
            this.way = way;
        }

        /// <summary>The line straight ahead of the view.</summary>
        public static SightLine Ahead(in Eye eye) => Along(eye, AHEAD * eye.FieldOfView, 0, 0);

        /// <summary>The line through a spot of the picture of 640 by 480, which may lie beyond its edges.</summary>
        public static SightLine Through(in Eye eye, Vector2 spot)
        {
            double ahead = THROUGH_PICTURE * eye.FieldOfView;
            double unit = ahead * Math.Tan(eye.FieldOfView / 2 * TO_RADIANS) / MIDDLE_ACROSS;
            return Along(eye, ahead, (spot.X - MIDDLE_ACROSS) * unit, (MIDDLE_DOWN - spot.Y) * unit);
        }

        /// <summary>The place at a share of the whole line.</summary>
        public Vector3 At(float share) => from + way * share;

        /// <summary>What the line meets first, seen by one who leads. He is not in his own way.</summary>
        public Meeting Meet(Level level)
        {
            // Many a panel that calls a lift is only a fence.
            var obstacles = new Obstacles(
                IN_THE_WAY, IN_THE_WAY | Matter.PlayerFence | Matter.Somebody, except: level.Leader);
            return level.Space.Move(from, from + way, Vector3.Zero, Vector3.Zero, obstacles);
        }

        // The view's roll does not count.
        private static SightLine Along(in Eye eye, double ahead, double right, double up)
        {
            double pitch = eye.Angles.X * TO_RADIANS;
            double yaw = eye.Angles.Y * TO_RADIANS;

            // What lies ahead and what lies up, each split into its part over the ground and its height.
            double over = ahead * Math.Cos(pitch) + up * Math.Sin(pitch);
            double height = up * Math.Cos(pitch) - ahead * Math.Sin(pitch);
            double alongX = over * Math.Cos(yaw) + right * Math.Sin(yaw);
            double alongY = over * Math.Sin(yaw) - right * Math.Cos(yaw);
            return new SightLine(eye.Place, new Vector3((float)alongX, (float)alongY, (float)height));
        }
    }
}
