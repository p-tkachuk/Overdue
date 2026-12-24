using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>How a fog falls evenly from its full strength at one end of its body to nothing at the other.</summary>
    internal readonly struct FogSlope
    {
        private const float FULL = 1f;

        // The lower end lies so far below the body.
        private const float BELOW = 2f;

        // Along the axis that it falls along; nothing for a fog that is as strong everywhere.
        private readonly Vector3 axis;
        private readonly bool isStrongestAbove;
        private readonly float lowest;
        private readonly float length;

        /// <param name="strongestAt">The digit that the map writes for the end where it is strongest.</param>
        /// <param name="lowest">The lowest coordinates of the body's corners.</param>
        /// <param name="highest">The highest ones.</param>
        public FogSlope(char strongestAt, Vector3 lowest, Vector3 highest)
        {
            (axis, isStrongestAbove) = strongestAt switch
            {
                '0' => (Vector3.UnitZ, false),
                '1' => (Vector3.UnitZ, true),
                '2' => (Vector3.UnitX, true),
                '3' => (Vector3.UnitX, false),
                '4' => (Vector3.UnitY, true),
                '5' => (Vector3.UnitY, false),
                _ => (Vector3.Zero, true),
            };
            this.lowest = Vector3.Dot(axis, lowest) - BELOW;
            length = Vector3.Dot(axis, highest) - this.lowest;
        }

        /// <summary>From 0 to 1.</summary>
        public float StrengthAt(Vector3 place)
        {
            if (axis == Vector3.Zero)
            {
                return FULL;
            }

            float share = (Vector3.Dot(axis, place) - lowest) / length;
            return isStrongestAbove ? share : FULL - share;
        }
    }
}
