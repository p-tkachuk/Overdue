using System;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Skills
{
    /// <summary>Which places are in a picture of 4 by 3 that shows what is ahead of an eye.</summary>
    internal readonly struct PictureBounds
    {
        private const float HEIGHT_OF_WIDTH = 3f / 4f;
        private const float HALF_CIRCLE = 180f;

        private readonly Vector3 eye;
        private readonly Vector3 ahead;
        private readonly Vector3 right;
        private readonly Vector3 up;

        // What is less far ahead is not in it.
        private readonly float nearest;

        // How far it reaches to each side, for each unit ahead of the eye.
        private readonly float reachToSide;
        private readonly float reachUp;

        public PictureBounds(in Eye from)
        {
            eye = from.Place;
            (float sinPitch, float cosPitch) = Turn(from.Angles.X);
            (float sinYaw, float cosYaw) = Turn(from.Angles.Y);
            (float sinRoll, float cosRoll) = Turn(from.Angles.Z);

            // A yaw above 0 turns to the left, from the X axis to the Y axis, and a pitch above 0 looks down.
            ahead = new Vector3(cosPitch * cosYaw, cosPitch * sinYaw, -sinPitch);
            var levelRight = new Vector3(sinYaw, -cosYaw, 0f);
            var levelUp = new Vector3(sinPitch * cosYaw, sinPitch * sinYaw, cosPitch);

            // With a roll above 0 the head leans to its right.
            right = levelRight * cosRoll - levelUp * sinRoll;
            up = levelUp * cosRoll + levelRight * sinRoll;

            nearest = HALF_CIRCLE / from.FieldOfView;
            reachToSide = MathF.Tan(InRadians(from.FieldOfView / 2f));
            reachUp = reachToSide * HEIGHT_OF_WIDTH;
        }

        public bool Has(Vector3 place)
        {
            Vector3 way = place - eye;
            float distance = Vector3.Dot(way, ahead);
            return distance >= nearest
                && MathF.Abs(Vector3.Dot(way, right)) <= distance * reachToSide
                && MathF.Abs(Vector3.Dot(way, up)) <= distance * reachUp;
        }

        private static (float Sin, float Cos) Turn(float degrees) =>
            (MathF.Sin(InRadians(degrees)), MathF.Cos(InRadians(degrees)));

        private static float InRadians(float degrees) => degrees * MathF.PI / HALF_CIRCLE;
    }
}
