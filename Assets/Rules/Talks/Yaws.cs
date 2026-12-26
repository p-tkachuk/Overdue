using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>Ways to face over the ground, in degrees: 0 along X, 90 along Y.</summary>
    internal static class Yaws
    {
        private const float HALF_TURN = 180f;
        private const float FULL_TURN = 360f;

        /// <summary>
        /// The yaw with which somebody faces another one: from 0 up to a full turn. It is the one he has when both
        /// stand on the same spot.
        /// </summary>
        public static float Toward(Entity who, Entity other)
        {
            Vector3 way = other.Place - who.Place;
            if (way.X == 0f && way.Y == 0f)
            {
                return who.Angles.Y;
            }

            float yaw = MathF.Atan2(way.Y, way.X) * HALF_TURN / MathF.PI;
            return yaw < 0f ? yaw + FULL_TURN : yaw;
        }

        /// <summary>Whether two are exactly the same way, also when a full turn lies between them.</summary>
        public static bool IsSame(float one, float other) => (one - other) % FULL_TURN == 0f;
    }
}
