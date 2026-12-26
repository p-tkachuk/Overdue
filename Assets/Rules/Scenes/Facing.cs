using System;
using System.Numerics;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>How a spot is turned: where it looks to, and what is up and left for it, all 1 long.</summary>
    internal readonly struct Facing
    {
        private const double DEGREES = 180.0 / Math.PI;

        private readonly Vector3 ahead;
        private readonly Vector3 up;
        private readonly Vector3 left;

        private Facing(Vector3 ahead, Vector3 up)
        {
            this.ahead = ahead;
            this.up = up;
            left = Vector3.Cross(up, ahead);
        }

        /// <summary>
        /// It looks from the spot's first corner to the second one, and up is the way out of the model. A spot whose
        /// corners are at one place or in one line looks anywhere that fits.
        /// </summary>
        public static Facing Of(in Spot spot)
        {
            Vector3 way = spot.Out;
            Vector3 ahead = OneLong(spot.Second - spot.First, AnyAcross(way));
            return new Facing(ahead, OneLong(way - ahead * Vector3.Dot(way, ahead), AnyAcross(ahead)));
        }

        /// <summary>
        /// The angles that a model needs so that a spot, which faces like this while the model has none, faces like
        /// another one.
        /// </summary>
        public Vector3 AnglesTo(in Facing other)
        {
            Vector3 front = Turn(Vector3.UnitX, other);
            Vector3 side = Turn(Vector3.UnitY, other);
            double yaw = Math.Atan2(front.Y, front.X);
            double pitch = Math.Atan2(-front.Z, Math.Sqrt((double)front.X * front.X + (double)front.Y * front.Y));

            // The roll is what is still missing after these two. So the three always fit together, also for a model
            // that looks straight up or down, where the yaw alone says nothing.
            var level = new Vector3((float)-Math.Sin(yaw), (float)Math.Cos(yaw), 0f);
            var top = new Vector3(
                (float)(Math.Sin(pitch) * Math.Cos(yaw)), (float)(Math.Sin(pitch) * Math.Sin(yaw)),
                (float)Math.Cos(pitch));
            double roll = Math.Atan2(-Vector3.Dot(side, top), Vector3.Dot(side, level));
            return new Vector3((float)(pitch * DEGREES), (float)(yaw * DEGREES), (float)(roll * DEGREES));
        }

        // Where a direction points when all is turned from this facing to the other one.
        private Vector3 Turn(Vector3 direction, in Facing other) =>
            other.ahead * Vector3.Dot(ahead, direction) + other.up * Vector3.Dot(up, direction)
            + other.left * Vector3.Dot(left, direction);

        private static Vector3 OneLong(Vector3 way, Vector3 otherwise)
        {
            float length = way.Length();
            return length > 0f ? way / length : otherwise;
        }

        // At a right angle to a direction that is 1 long.
        private static Vector3 AnyAcross(Vector3 direction) => Vector3.Normalize(Vector3.Cross(
            direction, Math.Abs(direction.X) < Math.Abs(direction.Y) ? Vector3.UnitX : Vector3.UnitY));
    }
}
