using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>The straight direction that a thing's words give, and how long a body is in it.</summary>
    internal static class Straight
    {
        private const string DIRECTION = "angle";
        private const string LIP = "lip";
        private const double UPWARDS = -1;
        private const double DOWNWARDS = -2;
        private const double TO_RADIANS = Math.PI / 180;

        /// <summary>A yaw along the ground, or straight up or down.</summary>
        public static Vector3 DirectionOf(Entity entity)
        {
            double angle = Wording.NumberOf(entity, DIRECTION);
            if (angle == UPWARDS)
            {
                return Vector3.UnitZ;
            }

            return angle == DOWNWARDS
                ? -Vector3.UnitZ
                : new Vector3((float)Math.Cos(angle * TO_RADIANS), (float)Math.Sin(angle * TO_RADIANS), 0);
        }

        /// <summary>
        /// How far a body goes that gives way by its own size, of which its lip is left: what is between two planes
        /// that are square to the direction and just hold its box. Below 0 it goes backwards.
        /// </summary>
        public static float LengthOf(Entity body, Vector3 direction, double usualLip) =>
            Vector3.Dot(body.Highest - body.Lowest, Vector3.Abs(direction))
            - (float)Wording.NumberOf(body, LIP, usualLip);
    }
}
