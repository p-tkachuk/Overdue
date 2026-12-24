using System;

namespace Overdue.Pictures
{
    /// <summary>A step of an animation: a picture that is laid over what is there.</summary>
    internal sealed class AnimationFrame
    {
        private const double SHORTEST_SECONDS = 1.0 / 60.0;

        private readonly Picture bitmap;
        private readonly int left;
        private readonly int top;
        private readonly double wait;

        /// <param name="left">Where the bitmap's left edge lies in the picture. All of it lies inside.</param>
        /// <param name="wait">For how many seconds it is seen beyond the shortest time; below 0 for no time.</param>
        /// <param name="next">The number of the frame after it; below 0 for none.</param>
        public AnimationFrame(Picture bitmap, int left, int top, double wait, int next)
        {
            this.bitmap = bitmap;
            this.left = left;
            this.top = top;
            this.wait = wait;
            Next = next;
        }

        /// <summary>The number of the frame after it. Only for one that is not the last.</summary>
        public int Next { get; }

        /// <summary>Whether the picture stays as it is after this one.</summary>
        public bool IsLast => Next < 0;

        /// <summary>Whether the next one is laid on at once, so that the two are seen together.</summary>
        public bool IsJoinedToNext => wait < 0 && !IsLast;

        /// <summary>For how long it is seen.</summary>
        public double Seconds => wait + SHORTEST_SECONDS;

        /// <returns>Whether that has changed any pixel.</returns>
        public bool LayOn(byte[] pixels, int width)
        {
            bool hasChanged = false;
            int rowSize = bitmap.Width * Picture.PIXEL_SIZE;
            for (int row = 0; row < bitmap.Height; row++)
            {
                ReadOnlySpan<byte> source = bitmap.Pixels.AsSpan(row * rowSize, rowSize);
                Span<byte> target = pixels.AsSpan(((top + row) * width + left) * Picture.PIXEL_SIZE, rowSize);
                if (!source.SequenceEqual(target))
                {
                    source.CopyTo(target);
                    hasChanged = true;
                }
            }

            return hasChanged;
        }
    }
}
