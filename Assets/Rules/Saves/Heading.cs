using System;
using System.Numerics;

namespace Overdue.Saves
{
    /// <summary>The direction that the word <see cref="WordKeys.ANGLE"/> gives to a door or a zone.</summary>
    internal static class Heading
    {
        // These two are no yaws.
        private const double UP = -1;
        private const double DOWN = -2;

        private const double HALF_TURN = 180;

        /// <param name="angle">A yaw in degrees, or one of the two above.</param>
        /// <returns>With a length of 1.</returns>
        public static Vector3 Of(double angle)
        {
            if (angle == UP)
            {
                return Vector3.UnitZ;
            }

            if (angle == DOWN)
            {
                return -Vector3.UnitZ;
            }

            double yaw = angle * Math.PI / HALF_TURN;
            return new Vector3((float)Math.Cos(yaw), (float)Math.Sin(yaw), 0f);
        }
    }
}
