using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Where a body stands, and how it is turned.</summary>
    internal readonly struct Pose
    {
        private const float TO_RADIANS = MathF.PI / 180;

        // By so much the last step of a way may be longer than the others. Places are rounded, and a way of ten steps
        // is not to take an eleventh for what the rounding left.
        private const float ROUNDING = 0.005f;

        public Pose(Vector3 place, Vector3 angles)
        {
            Place = place;
            Angles = angles;
        }

        public Vector3 Place { get; }

        /// <summary>Pitch, yaw and roll in degrees.</summary>
        public Vector3 Angles { get; }

        public static Pose Of(Entity body) => new Pose(body.Place, body.Angles);

        /// <summary>
        /// Goes straight towards another pose, by so many units or degrees, or all the way when no more is left.
        /// </summary>
        public Pose Toward(Pose goal, float step, out bool isThere)
        {
            Vector3 way = goal.Place - Place;
            Vector3 turn = goal.Angles - Angles;
            float left = way.Length() + turn.Length();
            isThere = left <= step + ROUNDING;
            return isThere ? goal : new Pose(Place + way * (step / left), Angles + turn * (step / left));
        }

        /// <summary>Where a place comes to that goes with a body from this pose to another one.</summary>
        public Vector3 Carry(Vector3 place, Pose to)
        {
            if (Angles == to.Angles)
            {
                return place + (to.Place - Place);
            }

            Vector3 onBody = Vector3.Transform(place - Place, Matrix4x4.Transpose(TurnBy(Angles)));
            return to.Place + Vector3.Transform(onBody, TurnBy(to.Angles));
        }

        // The roll comes first, then the pitch, and the yaw last.
        private static Matrix4x4 TurnBy(Vector3 angles) =>
            Matrix4x4.CreateRotationX(angles.Z * TO_RADIANS)
            * Matrix4x4.CreateRotationY(angles.X * TO_RADIANS)
            * Matrix4x4.CreateRotationZ(angles.Y * TO_RADIANS);
    }
}
