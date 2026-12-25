using System;
using System.Numerics;
using Overdue.Chance;

namespace Overdue.Particles
{
    /// <summary>Lets the particles of a generator begin: where, which way and how fast.</summary>
    internal sealed class Launcher
    {
        private const float FULL_TURN = 2f * MathF.PI;

        private readonly Dice dice;

        public Launcher(Dice dice)
        {
            this.dice = dice;
        }

        /// <param name="time">In the cycle of the generator.</param>
        /// <param name="age">How many milliseconds before the end of the frame it begins.</param>
        public Particle Launch(Generator generator, int time, int age, in EmitterMove move)
        {
            Vector3 start = generator.Follows ? Vector3.Zero : move.PlaceBefore(age);
            if (generator.HasBox)
            {
                start += generator.BoxAxes * dice.Between(move.Lowest, move.Highest);
            }

            return new Particle
            {
                Start = start,
                Velocity = VelocityAt(generator, time, move.Direction),
                Haste = generator.Haste != 0f ? dice.Between(1f, 1f + generator.Haste) : 1f,
                Turn = generator.BeginsTurned ? dice.Between(0f, FULL_TURN) : 0f,
                TurnSpeed = generator.Turns ? FULL_TURN * dice.Between(generator.LeastTurns, generator.MostTurns) : 0f,
            };
        }

        private Vector3 VelocityAt(Generator generator, int time, Vector3 direction)
        {
            Vector4 speeds = generator.Speeds.At(time);
            float speed = dice.Between(speeds.X, speeds.Y);
            if (speed == 0f)
            {
                return Vector3.Zero;
            }

            Vector4 angles = generator.Angles.At(time) * Axes.DEGREE;
            float cosine = dice.Between(MathF.Cos(angles.X), MathF.Cos(angles.Y));
            float sine = MathF.Sqrt(MathF.Max(0f, 1f - cosine * cosine));
            float around = dice.Between(0f, FULL_TURN);

            // Two ways across the direction, at right angles to each other.
            Vector3 other = MathF.Abs(direction.Z) < MathF.Abs(direction.X) ? Vector3.UnitZ : Vector3.UnitX;
            Vector3 side = Vector3.Normalize(Vector3.Cross(direction, other));
            Vector3 across = side * MathF.Cos(around) + Vector3.Cross(direction, side) * MathF.Sin(around);
            return (direction * cosine + across * sine) * speed;
        }
    }
}
