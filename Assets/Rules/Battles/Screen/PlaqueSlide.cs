using System;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>The way of a plaque from below the screen to its place, fast at first and then slower.</summary>
    internal sealed class PlaqueSlide
    {
        private const float PARTS_OF_WAY = 5f;

        private readonly Vector2 home;
        private Vector2 now;

        public PlaqueSlide(Vector2 start, Vector2 home)
        {
            now = start;
            this.home = home;
        }

        /// <summary>The left side of the plaque now.</summary>
        public int X => (int)now.X;

        /// <summary>Its top.</summary>
        public int Y => (int)now.Y;

        /// <summary>Goes on by one frame, however long it was.</summary>
        public void Frame() => now = new Vector2(Nearer(now.X, home.X), Nearer(now.Y, home.Y));

        private static float Nearer(float from, float to)
        {
            float step = (to - from) / PARTS_OF_WAY;
            return Math.Abs(to - from - step) < 1f ? to : from + step;
        }
    }
}
