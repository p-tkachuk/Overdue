using System;

namespace Overdue.Pictures
{
    /// <summary>
    /// A picture as its file has it. It never changes, and may be read by any thread. For one that moves this is how it
    /// starts.
    /// </summary>
    public sealed class Picture
    {
        /// <summary>Bytes for each pixel in <see cref="Pixels"/>.</summary>
        public const int PIXEL_SIZE = 4;

        private const int ALPHA = 3;

        /// <param name="pixels">Red, green, blue and alpha of each pixel, the top row first.</param>
        /// <param name="numbers">For a picture with a palette, one byte a pixel; else null.</param>
        /// <param name="movement">For a picture that moves; else null.</param>
        /// <param name="isTraced">As <see cref="IsTraced"/> says.</param>
        public Picture(
            int width, int height, byte[] pixels, bool hasAlpha, byte[] numbers = null, IMovement movement = null,
            bool isTraced = false)
        {
            if (width <= 0 || height <= 0 || pixels.Length != (long)width * height * PIXEL_SIZE
                || (numbers != null && numbers.Length != width * height))
            {
                throw new ArgumentException($"The pixels do not fit a picture of {width} by {height}.");
            }

            Width = width;
            Height = height;
            Pixels = pixels;
            HasAlpha = hasAlpha;
            Numbers = numbers;
            Movement = movement;
            IsTraced = isTraced;
            IsInvisible = hasAlpha && movement == null && IsClear(pixels);
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>
        /// Red, green, blue and alpha of each pixel, the top row first. Nobody writes into it.
        /// </summary>
        public byte[] Pixels { get; }

        /// <summary>
        /// Whether the file stores alpha, whatever its values. If not, every alpha is 255.
        /// </summary>
        public bool HasAlpha { get; }

        /// <summary>Whether nothing of it can be seen: a still picture with an alpha of 0 everywhere.</summary>
        public bool IsInvisible { get; }

        /// <summary>
        /// The number that each pixel's colour has in the palette, for a file with a palette; else null.
        /// </summary>
        public byte[] Numbers { get; }

        /// <summary>How it moves; null for a picture that is no moving one.</summary>
        public IMovement Movement { get; }

        /// <summary>
        /// Whether these are letters that we have drawn finer than the game has them (Painting's LetterTracer). They are
        /// shown smaller than they are, so each pixel of the window has the mean of all that lies under it.
        /// </summary>
        public bool IsTraced { get; }

        /// <summary>About how many bytes it takes up.</summary>
        public long Size => Pixels.Length + (Numbers?.Length ?? 0) + (Movement?.Size ?? 0);

        private static bool IsClear(byte[] pixels)
        {
            for (int at = ALPHA; at < pixels.Length; at += PIXEL_SIZE)
            {
                if (pixels[at] != 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
