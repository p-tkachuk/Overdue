using System;
using System.Numerics;

namespace Overdue.Walks
{
    /// <summary>Directions over the ground, and the yaws in degrees that stand for them.</summary>
    internal static class Yaws
    {
        private const float FULL_TURN = 360f;
        private const float DEGREES = 180f / MathF.PI;

        public static Vector2 DirectionOf(float yaw) => new Vector2(MathF.Cos(yaw / DEGREES), MathF.Sin(yaw / DEGREES));

        /// <summary>The nearest whole degree, from 0 to 359.</summary>
        public static float Of(Vector2 direction) =>
            Within(MathF.Round(MathF.Atan2(direction.Y, direction.X) * DEGREES));

        /// <summary>The same yaw from 0 to below 360; 0 for what is no number.</summary>
        public static float Within(float yaw)
        {
            float rest = yaw % FULL_TURN;
            return float.IsNaN(rest) || rest == 0f ? 0f : rest < 0f ? rest + FULL_TURN : rest;
        }

        /// <summary>Turns from one yaw to another the shorter way round, by no more than some degrees.</summary>
        public static float Turn(float from, float to, float most)
        {
            float way = MathF.IEEERemainder(to - from, FULL_TURN);
            return MathF.Abs(way) <= most ? to : Within(way < 0f ? from - most : from + most);
        }

        public static Vector2 RightOf(Vector2 direction) => new Vector2(direction.Y, -direction.X);

        /// <summary>A direction turned to the left by some degrees.</summary>
        public static Vector2 Turned(Vector2 direction, float degrees)
        {
            Vector2 turn = DirectionOf(degrees);
            return new Vector2(
                direction.X * turn.X - direction.Y * turn.Y, direction.X * turn.Y + direction.Y * turn.X);
        }

        /// <summary>The direction from one place to another over the ground; nothing when they are one.</summary>
        public static Vector2 Between(Vector3 from, Vector3 to)
        {
            Vector2 way = Ground(to) - Ground(from);
            float length = way.Length();
            return length > 0f && !float.IsInfinity(length) ? way / length : Vector2.Zero;
        }

        /// <summary>A place without its height.</summary>
        public static Vector2 Ground(Vector3 place) => new Vector2(place.X, place.Y);
    }
}
