using System;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>
    /// How much of each fine pixel of a square lies within outlines. The outlines are closed, and go round with what is
    /// within on their right.
    /// </summary>
    internal sealed class Coverage
    {
        // So short a piece of a line is not worth another round, in fine pixels.
        private const float NOTHING = 1e-5f;

        private readonly int side;
        private readonly float scale;

        // How much more of a pixel is covered than of the one before it in its row. A row has two places beyond its end.
        private readonly int row;
        private readonly float[] changes;

        /// <param name="side">How many fine pixels the square is wide and high.</param>
        /// <param name="scale">How many of them go into one of the outlines' own.</param>
        public Coverage(int side, float scale)
        {
            this.side = side;
            this.scale = scale;
            row = side + 2;
            changes = new float[row * side];
        }

        public void Clear() => Array.Clear(changes, 0, changes.Length);

        /// <summary>Adds a straight piece of an outline.</summary>
        public void Add(Vector2 from, Vector2 to)
        {
            from *= scale;
            to *= scale;
            Vector2 way = to - from;
            if (way.Y == 0f)
            {
                return;
            }

            // From one border between pixels to the next, so that each piece lies in one pixel.
            float length = way.Length();
            float share = 0f;
            while (share < 1f)
            {
                Vector2 at = from + way * share;
                float next = Math.Min(1f, share + Math.Min(ToBorder(at.X, way.X), ToBorder(at.Y, way.Y)));
                if ((next - share) * length < NOTHING)
                {
                    next = Math.Min(1f, share + NOTHING / length);
                }

                AddInPixel(from + way * ((share + next) / 2f), way.Y * (next - share));
                share = next;
            }
        }

        /// <summary>Gives how much of each fine pixel is covered, from 0 to 1, row by row.</summary>
        public void Read(float[] shares)
        {
            for (int y = 0; y < side; y++)
            {
                float covered = 0f;
                for (int x = 0; x < side; x++)
                {
                    covered += changes[y * row + x];
                    shares[y * side + x] = covered;
                }
            }
        }

        // How much of the way it is to the next border in one direction.
        private static float ToBorder(float at, float way)
        {
            if (way == 0f)
            {
                return float.MaxValue;
            }

            float border = way > 0f ? MathF.Floor(at) + 1f : MathF.Ceiling(at) - 1f;
            return (border - at) / way;
        }

        // What goes up has the inside on its right.
        private void AddInPixel(Vector2 middle, float down)
        {
            int x = Math.Clamp((int)middle.X, 0, side), y = Math.Clamp((int)middle.Y, 0, side - 1);
            float before = middle.X - x;
            changes[y * row + x] -= down * (1f - before);
            changes[y * row + x + 1] -= down * before;
        }
    }
}
