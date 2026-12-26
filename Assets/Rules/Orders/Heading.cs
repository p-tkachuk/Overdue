using System;
using System.Numerics;

namespace Overdue.Orders
{
    /// <summary>Angles in degrees, from 0 up to below 360.</summary>
    internal static class Heading
    {
        private const double WHOLE_TURN = 360.0;
        private const double DEGREES = 180.0 / Math.PI;

        /// <summary>The same angle within a whole turn.</summary>
        public static float Within(double angle)
        {
            double rest = angle % WHOLE_TURN;
            float within = (float)(rest < 0.0 ? rest + WHOLE_TURN : rest);

            // A little below 0 is rounded up to the whole turn.
            return within < WHOLE_TURN ? within : 0f;
        }

        /// <summary>The yaw of the way over the ground; 0 when there is none.</summary>
        public static float Between(Vector3 from, Vector3 to) =>
            Within(Math.Atan2(to.Y - from.Y, to.X - from.X) * DEGREES);
    }
}
