using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// The squares of a picture of which a frame is made: the corners, and one for each side, which comes again and
    /// again.
    /// </summary>
    internal readonly struct FrameSquares
    {
        // The board is four squares wide and high.
        private const int SQUARE = 16;
        private const int LAST = 3 * SQUARE;
        private const int BOARD = LAST + SQUARE;

        private readonly Picture picture;
        private readonly PlayedPicture played;

        /// <param name="picture">One that <see cref="IsFrame"/>.</param>
        /// <param name="played">Null for one that stands still.</param>
        public FrameSquares(Picture picture, PlayedPicture played)
        {
            this.picture = picture;
            this.played = played;
        }

        /// <summary>Whether a picture has room for the squares.</summary>
        public static bool IsFrame(Picture picture) => picture.Width >= BOARD && picture.Height >= BOARD;

        /// <summary>Puts them round a box.</summary>
        /// <param name="from">Its upper left corner.</param>
        public void Paint(List<Cutout> to, Vector2 from, Vector2 size)
        {
            Vector2 end = from + size;
            Vector2 before = from - new Vector2(SQUARE);
            var whole = new Vector2(SQUARE);
            Add(to, before, new Vector2(0f, 0f), whole);
            Add(to, new Vector2(end.X, before.Y), new Vector2(LAST, 0f), whole);
            Add(to, end, new Vector2(LAST, LAST), whole);
            Add(to, new Vector2(before.X, end.Y), new Vector2(0f, LAST), whole);

            for (float along = 0f; along < size.X; along += SQUARE)
            {
                var cut = new Vector2(Math.Min(SQUARE, size.X - along), SQUARE);
                Add(to, new Vector2(from.X + along, before.Y), new Vector2(SQUARE, 0f), cut);
                Add(to, new Vector2(from.X + along, end.Y), new Vector2(SQUARE, LAST), cut);
            }

            for (float along = 0f; along < size.Y; along += SQUARE)
            {
                var cut = new Vector2(SQUARE, Math.Min(SQUARE, size.Y - along));
                Add(to, new Vector2(before.X, from.Y + along), new Vector2(0f, SQUARE), cut);
                Add(to, new Vector2(end.X, from.Y + along), new Vector2(LAST, SQUARE), cut);
            }
        }

        // A part of the picture in its own size.
        private void Add(List<Cutout> to, Vector2 place, Vector2 part, Vector2 size) =>
            to.Add(new Cutout(picture, place, place + size, part, part + size, Vector4.One, played));
    }
}
