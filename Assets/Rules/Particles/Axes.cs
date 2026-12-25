using System;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>Which ways are ahead, right and up for one who looks along angles. Each is 1 long.</summary>
    internal readonly struct Axes
    {
        public const float DEGREE = (float)(Math.PI / 180.0);

        /// <param name="angles">Pitch, yaw and roll in degrees; a positive pitch looks down.</param>
        public Axes(Vector3 angles)
        {
            Vector3 turns = angles * DEGREE;
            float level = MathF.Cos(turns.X);
            float cosine = MathF.Cos(turns.Y);
            float sine = MathF.Sin(turns.Y);
            Ahead = new Vector3(level * cosine, level * sine, -MathF.Sin(turns.X));
            var right = new Vector3(sine, -cosine, 0f);
            var sides = new Sides(right, Vector3.Cross(right, Ahead));
            Sides = sides.TurnedWithTheClock(turns.Z);
        }

        public Vector3 Ahead { get; }

        /// <summary>Right and up as one sees them who looks so.</summary>
        public Sides Sides { get; }
    }
}
