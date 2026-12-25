using System;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>How a flat square stands in the map: which way its right side is, and which way its top.</summary>
    internal readonly struct Sides
    {
        public Sides(Vector3 right, Vector3 up)
        {
            Right = right;
            Up = up;
        }

        public Vector3 Right { get; }

        public Vector3 Up { get; }

        /// <summary>The same square turned about its middle, for who sees it from the front.</summary>
        /// <param name="turn">In radians.</param>
        public Sides TurnedWithTheClock(float turn)
        {
            float cosine = MathF.Cos(turn);
            float sine = MathF.Sin(turn);
            return new Sides(Right * cosine - Up * sine, Up * cosine + Right * sine);
        }
    }
}
